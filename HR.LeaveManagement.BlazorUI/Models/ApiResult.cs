namespace HR.LeaveManagement.BlazorUI.Models;

// The client keeps the HTTP validation contract without depending on Application.
public sealed record ApiResult<T>(bool IsSuccess, T? Value, string? Message,
    IReadOnlyDictionary<string, string[]> Errors)
{
    public static ApiResult<T> Success(T value) => new(true, value, null, new Dictionary<string, string[]>());
    public static ApiResult<T> Invalid(string message, IReadOnlyDictionary<string, string[]> errors) =>
        new(false, default, message, errors);
}
