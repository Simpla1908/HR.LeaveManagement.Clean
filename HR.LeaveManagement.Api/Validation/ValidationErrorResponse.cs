using HR.LeaveManagement.Application.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace HR.LeaveManagement.Api.Validation;

public sealed record ValidationErrorResponse(IReadOnlyDictionary<string, string[]> Errors)
{
    public string Message => "Une ou plusieurs erreurs de validation.";
}

public sealed record ApiErrorResponse(string Message, IReadOnlyDictionary<string, string[]> Errors);

public static class ValidationResultExtensions
{
    public static IActionResult ToActionResult<T>(this ControllerBase controller, Result<T> result,
        Func<T, IActionResult> onSuccess) => result.IsSuccess
        ? onSuccess(result.Value!)
        : result.ErrorKind switch
        {
            ErrorKind.NotFound => controller.NotFound(new ApiErrorResponse(result.Message!, result.Errors)),
            ErrorKind.Forbidden => controller.StatusCode(StatusCodes.Status403Forbidden, new ApiErrorResponse(result.Message!, result.Errors)),
            _ => controller.BadRequest(new ValidationErrorResponse(result.Errors))
        };

    public static BadRequestObjectResult InvalidField(this ControllerBase controller, string field, string message) =>
        controller.BadRequest(new ValidationErrorResponse(new Dictionary<string, string[]> { [field] = [message] }));
}
