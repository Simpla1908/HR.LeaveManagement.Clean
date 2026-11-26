using System.ComponentModel.DataAnnotations;

namespace HR.LeaveManagement.Application.Common.Validation;

public static class RequestValidation
{
    // Keep validation available to callers outside the API as well.
    public static IReadOnlyDictionary<string, string[]> GetErrors(object request)
    {
        var failures = new List<ValidationResult>();
        Validator.TryValidateObject(request, new ValidationContext(request), failures, validateAllProperties: true);
        return failures.SelectMany(failure =>
                failure.MemberNames.DefaultIfEmpty(string.Empty).Select(member =>
                    (Member: member, Message: failure.ErrorMessage ?? "La valeur fournie est invalide.")))
            .GroupBy(x => x.Member)
            .ToDictionary(group => group.Key, group => group.Select(x => x.Message).Distinct().ToArray());
    }
}
