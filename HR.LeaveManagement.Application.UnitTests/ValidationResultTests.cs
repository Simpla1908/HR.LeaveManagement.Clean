using FluentValidation.Results;
using HR.LeaveManagement.Application.Common.Results;
using HR.LeaveManagement.Application.Contracts.Email;
using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Application.Contracts.Logging;
using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Application.Features.LeaveAllocations.Requests.Commands;
using HR.LeaveManagement.Application.Features.LeaveRequest.Commands.CancelLeaveRequest;
using HR.LeaveManagement.Application.Features.LeaveRequest.Commands.ChangeLeaveRequestApproval;
using HR.LeaveManagement.Application.Features.LeaveRequest.Commands.DeleteLeaveRequest;
using HR.LeaveManagement.Application.Features.LeaveRequest.Commands.UpdateLeaveRequest;
using HR.LeaveManagement.Application.Features.LeaveRequests.Requests.Commands;
using HR.LeaveManagement.Application.Features.LeaveType.Commands.CreateLeaveType;
using HR.LeaveManagement.Application.Features.LeaveType.Commands.DeleteLeaveType;
using HR.LeaveManagement.Application.Features.LeaveType.Commands.UpdateLeaveType;
using HR.LeaveManagement.Application.Features.LeaveType.Queries.GetLeaveTypeDetails;
using HR.LeaveManagement.Application.Features.LeaveAllocation.Queries.GetLeaveAllocationDetails;
using HR.LeaveManagement.Application.Features.LeaveAllocation.Queries.GetLeaveAllocations;
using HR.LeaveManagement.Application.Features.LeaveRequests.Requests.Queries;
using HR.LeaveManagement.Application.Features.LeaveRequest.Queries.GetLeaveRequestList;
using HR.LeaveManagement.Application.Models.Email;
using HR.LeaveManagement.Application.Models.Identity;
using HR.LeaveManagement.Domain;
using HR.LeaveManagement.Domain.Common;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace HR.LeaveManagement.Application.UnitTests;

public class ValidationResultTests
{
    [Fact]
    public async Task Missing_resources_return_not_found_in_queries_and_transactions_without_writes()
    {
        using var harness = new Harness();
        var token = TestContext.Current.CancellationToken;
        Assert.Equal(ErrorKind.NotFound, (await harness.Sender.Send(new GetLeaveTypeDetailsQuery(999), token)).ErrorKind);
        Assert.Equal(ErrorKind.NotFound, (await harness.Sender.Send(new GetLeaveAllocationDetailQuery { Id = 999 }, token)).ErrorKind);
        Assert.Equal(ErrorKind.NotFound, (await harness.Sender.Send(new GetLeaveRequestDetailQuery { Id = 999 }, token)).ErrorKind);
        Assert.Equal(ErrorKind.NotFound, (await harness.Sender.Send(new CancelLeaveRequestCommand { Id = 999 }, token)).ErrorKind);
        Assert.Equal(ErrorKind.NotFound, (await harness.Sender.Send(new ChangeLeaveRequestApprovalCommand { Id = 999, Approved = true }, token)).ErrorKind);
        Assert.Equal(ErrorKind.NotFound, (await harness.Sender.Send(new DeleteLeaveAllocationCommand { Id = 999 }, token)).ErrorKind);
        harness.AssertNoChanges();
    }

    [Fact]
    public async Task Forbidden_access_is_returned_without_reading_sensitive_data_or_changing_balances()
    {
        using var harness = new Harness();
        harness.User.IsAdministrator = false;
        harness.User.UserId = "other";
        var token = TestContext.Current.CancellationToken;
        Assert.Equal(ErrorKind.Forbidden, (await harness.Sender.Send(new GetLeaveRequestDetailQuery { Id = 1 }, token)).ErrorKind);
        Assert.Equal(ErrorKind.Forbidden, (await harness.Sender.Send(new CancelLeaveRequestCommand { Id = 1 }, token)).ErrorKind);
        Assert.Equal(ErrorKind.Forbidden, (await harness.Sender.Send(new ChangeLeaveRequestApprovalCommand { Id = 1, Approved = true }, token)).ErrorKind);
        Assert.Equal(ErrorKind.Forbidden, (await harness.Sender.Send(new DeleteLeaveAllocationCommand { Id = 1 }, token)).ErrorKind);
        harness.User.UserId = null;
        Assert.Equal(ErrorKind.Forbidden, (await harness.Sender.Send(new GetLeaveRequestListQuery(), token)).ErrorKind);
        Assert.Equal(ErrorKind.Forbidden, (await harness.Sender.Send(new GetLeaveAllocationListQuery(), token)).ErrorKind);
        harness.AssertNoChanges();
        Assert.Equal(10, harness.Allocations.Entity.NumberOfDays);
    }

    [Fact]
    public void Errors_are_grouped_by_field_without_losing_messages()
    {
        var result = Result<int>.Invalid([
            new ValidationFailure("Name", "Required"),
            new ValidationFailure("Name", "Too long"),
            new ValidationFailure("DefaultDays", "Must be positive")]);
        Assert.False(result.IsSuccess);
        Assert.Equal(["Required", "Too long"], result.Errors["Name"]);
        Assert.Equal(["Must be positive"], result.Errors["DefaultDays"]);
    }

    [Theory]
    [InlineData("create-type", "Name")]
    [InlineData("update-type", "DefaultDays")]
    [InlineData("create-allocation", "LeaveTypeId")]
    [InlineData("update-allocation", "NumberOfDays")]
    [InlineData("create-request", "EndDate")]
    [InlineData("update-request", "RequestComments")]
    [InlineData("approval", "Id")]
    public async Task Invalid_commands_return_errors_before_transactions_or_writes(string operation, string field)
    {
        using var harness = new Harness();
        object command = operation switch
        {
            "create-type" => new CreateLeaveTypeCommand { Name = "", DefaultDays = 10 },
            "update-type" => new UpdateLeaveTypeCommand { Id = 1, Name = "Annual", DefaultDays = 0 },
            "create-allocation" => new CreateLeaveAllocationCommand { LeaveTypeId = 999 },
            "update-allocation" => new UpdateLeaveAllocationCommand { Id = 1, LeaveTypeId = 1, Period = 2030, NumberOfDays = -1 },
            "create-request" => new CreateLeaveRequestCommand { LeaveTypeId = 1, StartDate = new(2030, 1, 3), EndDate = new(2030, 1, 1) },
            "update-request" => new UpdateLeaveRequestCommand { Id = 1, LeaveTypeId = 1, StartDate = new(2030, 1, 1), EndDate = new(2030, 1, 2), RequestComments = new string('x', 1001) },
            "approval" => new ChangeLeaveRequestApprovalCommand { Id = 0, Approved = true },
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };

        var response = await harness.Sender.Send(command, TestContext.Current.CancellationToken);
        var errors = response is Result<int> created ? created.Errors : Assert.IsType<Result<Unit>>(response).Errors;
        Assert.Contains(field, errors.Keys);
        Assert.Equal(0, harness.UnitOfWork.Calls);
        harness.AssertNoChanges();
    }

    [Theory]
    [InlineData("create-request", "EndDate")]
    [InlineData("missing-allocation", "LeaveTypeId")]
    [InlineData("update-request", "Id")]
    [InlineData("delete-request", "Id")]
    [InlineData("cancel-request", "LeaveTypeId")]
    [InlineData("approval", "Approved")]
    [InlineData("cancelled-approval", "Approved")]
    [InlineData("legacy-dates", "EndDate")]
    [InlineData("update-allocation", "Period")]
    [InlineData("delete-allocation", "Id")]
    [InlineData("delete-type", "Id")]
    public async Task Business_validation_returns_errors_without_mutations_or_notifications(string operation, string field)
    {
        using var harness = new Harness();
        harness.Request.Approved = true;
        harness.Types.InUse = true;
        harness.Allocations.Entity.NumberOfDays = 1;
        if (operation is "cancel-request" or "missing-allocation") harness.Allocations.Missing = true;
        if (operation == "cancelled-approval") harness.Request.Cancelled = true;
        if (operation is "approval" or "cancelled-approval" or "legacy-dates") harness.Request.Approved = null;
        if (operation == "legacy-dates") harness.Request.EndDate = new(2029, 1, 1);
        object command = operation switch
        {
            "create-request" or "missing-allocation" => new CreateLeaveRequestCommand { LeaveTypeId = 1, StartDate = new(2030, 1, 1), EndDate = new(2030, 1, 3) },
            "update-request" => new UpdateLeaveRequestCommand { Id = 1, LeaveTypeId = 1, StartDate = new(2030, 1, 1), EndDate = new(2030, 1, 2) },
            "delete-request" => new DeleteLeaveRequestCommand { Id = 1 },
            "cancel-request" => new CancelLeaveRequestCommand { Id = 1 },
            "approval" or "cancelled-approval" or "legacy-dates" => new ChangeLeaveRequestApprovalCommand { Id = 1, Approved = true },
            "update-allocation" => new UpdateLeaveAllocationCommand { Id = 1, LeaveTypeId = 1, Period = 2031, NumberOfDays = 5 },
            "delete-allocation" => new DeleteLeaveAllocationCommand { Id = 1 },
            "delete-type" => new DeleteLeaveTypeCommand { Id = 1 },
            _ => throw new ArgumentOutOfRangeException(nameof(operation))
        };
        var response = Assert.IsType<Result<Unit>>(await harness.Sender.Send(command, TestContext.Current.CancellationToken));
        Assert.False(response.IsSuccess);
        Assert.Contains(field, response.Errors.Keys);
        harness.AssertNoChanges();
        Assert.Equal(1, harness.Allocations.Entity.NumberOfDays);
        Assert.Equal(0, harness.Request.DeductedDays);
    }

    [Fact]
    public async Task Successful_approval_debits_once_and_notifies_only_after_success()
    {
        using var harness = new Harness();
        var command = new ChangeLeaveRequestApprovalCommand { Id = 1, Approved = true };
        Assert.True((await harness.Sender.Send(command, TestContext.Current.CancellationToken)).IsSuccess);
        Assert.True((await harness.Sender.Send(command, TestContext.Current.CancellationToken)).IsSuccess);
        Assert.Equal(7, harness.Allocations.Entity.NumberOfDays);
        Assert.Equal(3, harness.Request.DeductedDays);
        Assert.Equal(1, harness.User.Notifications);
    }

    [Fact]
    public async Task Unexpected_failures_and_cancellation_are_not_converted_to_validation()
    {
        using var harness = new Harness();
        harness.Types.Failure = new InvalidOperationException("Database unavailable");
        await Assert.ThrowsAsync<InvalidOperationException>(() => harness.Sender.Send(
            new CreateLeaveAllocationCommand { LeaveTypeId = 1 }, TestContext.Current.CancellationToken));
        harness.Types.Failure = null;
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => harness.Sender.Send(
            new CreateLeaveAllocationCommand { LeaveTypeId = 1 }, cancellation.Token));
        harness.AssertNoChanges();
    }

    private sealed class Harness : IDisposable
    {
        public LeaveRequest Request { get; } = new() { Id = 1, RequestingEmployeeId = "employee", LeaveTypeId = 1, StartDate = new(2030, 1, 1), EndDate = new(2030, 1, 3) };
        public TypeRepository Types { get; } = new(new LeaveType { Id = 1, Name = "Annual", DefaultDays = 10 });
        public AllocationRepository Allocations { get; } = new(new LeaveAllocation { Id = 1, EmployeeId = "employee", LeaveTypeId = 1, Period = 2030, NumberOfDays = 10 });
        public TestUnitOfWork UnitOfWork { get; } = new();
        public TestUser User { get; } = new();
        public RequestRepository Requests { get; }
        private readonly ServiceProvider provider;
        public ISender Sender => provider.GetRequiredService<ISender>();
        public Harness()
        {
            Requests = new(Request);
            var services = new ServiceCollection().AddLogging().AddApplicationServices();
            services.AddSingleton<ILeaveTypeRepository>(Types);
            services.AddSingleton<ILeaveAllocationRepository>(Allocations);
            services.AddSingleton<ILeaveRequestRepository>(Requests);
            services.AddSingleton<IUnitOfWork>(UnitOfWork);
            services.AddSingleton<IUserService>(User);
            services.AddSingleton<IEmailSender, TestEmail>();
            services.AddSingleton(typeof(IAppLogger<>), typeof(TestLogger<>));
            provider = services.BuildServiceProvider();
        }
        public void AssertNoChanges()
        {
            Assert.Equal(0, Types.Writes + Allocations.Writes + Requests.Writes);
            Assert.Equal(0, User.Notifications);
        }
        public void Dispose() => provider.Dispose();
    }

    private class Repository<T>(T entity) : IGenericRepository<T> where T : BaseEntity
    {
        public T Entity { get; } = entity;
        public int Writes { get; private set; }
        public Exception? Failure { get; set; }
        public Task<T?> GetByIdAsync(int id) => Failure is not null ? Task.FromException<T?>(Failure) : Task.FromResult(id == Entity.Id ? Entity : null);
        public Task<IReadOnlyList<T>> GetAsync() => Task.FromResult<IReadOnlyList<T>>([Entity]);
        public Task CreateAsync(T entity) { Writes++; return Task.CompletedTask; }
        public Task UpdateAsync(T entity) { Writes++; return Task.CompletedTask; }
        public Task DeleteAsync(T entity) { Writes++; return Task.CompletedTask; }
    }
    private sealed class TypeRepository(LeaveType entity) : Repository<LeaveType>(entity), ILeaveTypeRepository
    {
        public bool InUse { get; set; }
        public Task<bool> IsLeaveTypeUnique(string name) => Task.FromResult(true);
        public Task<bool> IsInUseAsync(int id) => Task.FromResult(InUse);
    }
    private sealed class RequestRepository(LeaveRequest entity) : Repository<LeaveRequest>(entity), ILeaveRequestRepository
    {
        public Task<LeaveRequest?> GetLeaveRequestWithDetails(int id) => GetByIdAsync(id);
        public Task<List<LeaveRequest>> GetLeaveRequestsWithDetails() => Task.FromResult(new List<LeaveRequest> { Entity });
        public Task<List<LeaveRequest>> GetLeaveRequestsWithDetails(string userId) => GetLeaveRequestsWithDetails();
    }
    private sealed class AllocationRepository(LeaveAllocation entity) : Repository<LeaveAllocation>(entity), ILeaveAllocationRepository
    {
        public bool Missing { get; set; }
        public Task<LeaveAllocation?> GetLeaveAllocationWithDetails(int id) => GetByIdAsync(id);
        public Task<List<LeaveAllocation>> GetLeaveAllocationsWithDetails() => Task.FromResult(new List<LeaveAllocation> { Entity });
        public Task<List<LeaveAllocation>> GetLeaveAllocationsWithDetails(string userId) => GetLeaveAllocationsWithDetails();
        public Task<bool> AllocationExists(string userId, int typeId, int period) => Task.FromResult(!Missing);
        public Task AddAllocations(List<LeaveAllocation> allocations) => CreateAsync(allocations[0]);
        public Task<LeaveAllocation?> GetUserAllocations(string userId, int typeId, int period) => Task.FromResult(Missing ? null : Entity);
    }
    private sealed class TestUnitOfWork : IUnitOfWork
    {
        public int Calls { get; private set; }
        public Task<T> ExecuteAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken = default) { Calls++; cancellationToken.ThrowIfCancellationRequested(); return action(); }
    }
    private sealed class TestUser : IUserService
    {
        public int Notifications { get; private set; }
        public string? UserId { get; set; } = "employee";
        public bool IsAdministrator { get; set; } = true;
        public Task<Employee?> GetEmployee(string userId) { Notifications++; return Task.FromResult<Employee?>(null); }
        public Task<List<Employee>> GetEmployees() => Task.FromResult(new List<Employee>());
    }
    private sealed class TestEmail : IEmailSender
    {
        public Task<bool> SendEmail(EmailMessage email) => Task.FromResult(true);
    }
    private sealed class TestLogger<T> : IAppLogger<T>
    {
        public void LogInformation(string message, params object[] args) { }
        public void LogWarning(string message, params object[] args) { }
        public void LogError(Exception exception, string message, params object[] args) { }
    }
}
