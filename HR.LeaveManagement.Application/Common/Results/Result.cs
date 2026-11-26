using FluentValidation.Results;

namespace HR.LeaveManagement.Application.Common.Results;

public enum ErrorKind { None, Validation, NotFound, Forbidden }

// Expected failures are outcomes independent of HTTP or persistence.
public sealed class Result<T>
{
    private Result(ErrorKind errorKind, T? value, IReadOnlyDictionary<string, string[]> errors, string? message = null)
    {
        ErrorKind = errorKind;
        Value = value;
        Message = message;
        Errors = new System.Collections.ObjectModel.ReadOnlyDictionary<string, string[]>(
            errors.ToDictionary(x => x.Key, x => x.Value.ToArray()));
    }

    public bool IsSuccess => ErrorKind == ErrorKind.None;
    public ErrorKind ErrorKind { get; }
    public string? Message { get; }
    public T? Value { get; }
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public static Result<T> Success(T value) => new(ErrorKind.None, value,
        new Dictionary<string, string[]>());

    public static Result<T> Invalid(string propertyName, string message) =>
        Invalid(new Dictionary<string, string[]> { [propertyName] = [message] });

    public static Result<T> Invalid(IEnumerable<ValidationFailure> failures) =>
        Invalid(failures.GroupBy(x => x.PropertyName).ToDictionary(
            group => group.Key, group => group.Select(x => x.ErrorMessage).Distinct().ToArray()));

    public static Result<T> Invalid(IReadOnlyDictionary<string, string[]> errors)
    {
        if (errors.Count == 0)
            throw new ArgumentException("A validation failure must contain at least one error.", nameof(errors));

        return new Result<T>(ErrorKind.Validation, default, errors, "Une ou plusieurs erreurs de validation.");
    }

    public static Result<T> NotFound(string resource, object key) => new(ErrorKind.NotFound, default,
        new Dictionary<string, string[]>(), $"{resource} ({key}) est introuvable.");

    public static Result<T> Forbidden() => new(ErrorKind.Forbidden, default,
        new Dictionary<string, string[]>(), "Vous n'avez pas accès à cette opération.");

    public Result<TNext> Map<TNext>(Func<T, TNext> map) => IsSuccess
        ? Result<TNext>.Success(map(Value!))
        : new Result<TNext>(ErrorKind, default, Errors, Message);
}
