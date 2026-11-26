using System.Reflection;
using System.Text.Json;
using HR.LeaveManagement.Api;
using HR.LeaveManagement.Api.Controllers;
using HR.LeaveManagement.Api.Validation;
using HR.LeaveManagement.Application.Common.Results;
using HR.LeaveManagement.Application.Features.LeaveAllocations.Requests.Commands;
using HR.LeaveManagement.Application.Features.LeaveRequest.Commands.ChangeLeaveRequestApproval;
using HR.LeaveManagement.Application.Features.LeaveRequest.Commands.UpdateLeaveRequest;
using HR.LeaveManagement.Application.Features.LeaveRequests.Requests.Commands;
using HR.LeaveManagement.Application.Features.LeaveType.Commands.CreateLeaveType;
using HR.LeaveManagement.Application.Features.LeaveType.Commands.UpdateLeaveType;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace HR.LeaveManagement.Persistence.IntegrationTests;

// Exercise the API boundary without a SQL Server dependency.
public class ValidationResponseTests
{
    [Theory]
    [InlineData(ErrorKind.Forbidden, 403)]
    [InlineData(ErrorKind.NotFound, 404)]
    public void Expected_failures_preserve_their_status_when_mapped_between_result_types(ErrorKind kind, int status)
    {
        var result = kind == ErrorKind.Forbidden ? Result<string>.Forbidden() : Result<string>.NotFound("LeaveRequest", 999);
        var controller = new LeaveRequestsController(DispatchProxy.Create<ISender, SenderStub>());
        var response = Assert.IsAssignableFrom<ObjectResult>(controller.ToActionResult(result.Map(_ => Unit.Value), _ => controller.NoContent()));
        Assert.Equal(status, response.StatusCode);
        Assert.False(string.IsNullOrWhiteSpace(Assert.IsType<ApiErrorResponse>(response.Value).Message));
    }

    [Theory]
    [InlineData("create-type")]
    [InlineData("update-type")]
    [InlineData("delete-type")]
    [InlineData("create-allocation")]
    [InlineData("update-allocation")]
    [InlineData("delete-allocation")]
    [InlineData("create-request")]
    [InlineData("update-request")]
    [InlineData("cancel-request")]
    [InlineData("approval")]
    [InlineData("delete-request")]
    public async Task Every_command_maps_validation_to_400_with_the_same_json(string operation)
    {
        var result = Assert.IsType<BadRequestObjectResult>(await Invoke(operation, success: false));
        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
        var json = JsonSerializer.SerializeToElement(result.Value, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Equal("Une ou plusieurs erreurs de validation.", json.GetProperty("message").GetString());
        Assert.Equal("Invalid value", json.GetProperty("errors").GetProperty("Field")[0].GetString());
        Assert.Equal(2, json.EnumerateObject().Count());
    }

    [Theory]
    [InlineData("create-type", 201)]
    [InlineData("update-type", 204)]
    [InlineData("delete-type", 204)]
    [InlineData("create-allocation", 204)]
    [InlineData("update-allocation", 204)]
    [InlineData("delete-allocation", 204)]
    [InlineData("create-request", 204)]
    [InlineData("update-request", 204)]
    [InlineData("cancel-request", 204)]
    [InlineData("approval", 204)]
    [InlineData("delete-request", 204)]
    public async Task Successful_commands_keep_their_http_status_and_creation_id(string operation, int status)
    {
        var result = await Invoke(operation, success: true);
        if (status == 204) Assert.IsType<NoContentResult>(result);
        else
        {
            var created = Assert.IsType<CreatedAtRouteResult>(result);
            Assert.Equal(status, created.StatusCode);
            Assert.Equal(42, created.RouteValues!["id"]);
            Assert.Equal(42, JsonSerializer.SerializeToElement(created.Value).GetProperty("id").GetInt32());
        }
    }

    [Fact]
    public void Model_binding_errors_use_the_validation_contract_without_exposing_exception_details()
    {
        using var provider = new ServiceCollection().AddApiControllers().Services.BuildServiceProvider();
        var options = provider.GetRequiredService<IOptions<ApiBehaviorOptions>>().Value;
        var state = new ModelStateDictionary();
        state.AddModelError("StartDate", new InvalidOperationException("Private technical detail"), new EmptyModelMetadataProvider().GetMetadataForType(typeof(DateTime)));
        var context = new ActionContext(new DefaultHttpContext(), new RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor(), state);
        var response = Assert.IsType<BadRequestObjectResult>(options.InvalidModelStateResponseFactory(context));
        var body = Assert.IsType<ValidationErrorResponse>(response.Value);
        Assert.Equal("Une ou plusieurs erreurs de validation.", body.Message);
        Assert.NotEmpty(body.Errors["StartDate"]);
        Assert.DoesNotContain("Private technical detail", string.Join(" ", body.Errors["StartDate"]));
    }

    private static Task<IActionResult> Invoke(string operation, bool success)
    {
        var sender = DispatchProxy.Create<ISender, SenderStub>();
        ((SenderStub)sender).Success = success;
        var types = new LeaveTypesController(sender);
        var allocations = new LeaveAllocationsController(sender);
        var requests = new LeaveRequestsController(sender);
        var token = TestContext.Current.CancellationToken;
        return operation switch
        {
            "create-type" => types.Create(new CreateLeaveTypeCommand(), token),
            "update-type" => types.Update(1, new UpdateLeaveTypeCommand { Id = 1 }, token),
            "delete-type" => types.Delete(1, token),
            "create-allocation" => allocations.Create(new CreateLeaveAllocationCommand(), token),
            "update-allocation" => allocations.Update(1, new UpdateLeaveAllocationCommand { Id = 1 }, token),
            "delete-allocation" => allocations.Delete(1, token),
            "create-request" => requests.Create(new CreateLeaveRequestCommand(), token),
            "update-request" => requests.Update(1, new UpdateLeaveRequestCommand { Id = 1 }, token),
            "cancel-request" => requests.Cancel(1, token),
            "approval" => requests.ChangeApproval(1, new ChangeLeaveRequestApprovalCommand { Id = 1 }, token),
            "delete-request" => requests.Delete(1, token),
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
    }

    public class SenderStub : DispatchProxy
    {
        public bool Success { get; set; }
        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod!.ReturnType == typeof(Task<Result<int>>))
                return Task.FromResult(Success ? Result<int>.Success(42) : Result<int>.Invalid("Field", "Invalid value"));
            return Task.FromResult(Success ? Result<Unit>.Success(Unit.Value) : Result<Unit>.Invalid("Field", "Invalid value"));
        }
    }
}
