using Microsoft.AspNetCore.Identity;

namespace HR.LeaveManagement.Identity.Services;

internal static class IdentityValidation
{
    public static IReadOnlyDictionary<string, string[]> GetErrors(this IdentityResult result) =>
        result.Errors.GroupBy(error => GetField(error.Code)).ToDictionary(
            group => group.Key, group => group.Select(error => error.Description).Distinct().ToArray());

    private static string GetField(string code)
    {
        if (code.Contains("Password", StringComparison.OrdinalIgnoreCase)) return "Password";
        if (code.Contains("Email", StringComparison.OrdinalIgnoreCase)) return "Email";
        if (code.Contains("UserName", StringComparison.OrdinalIgnoreCase)) return "UserName";
        if (code.Contains("Role", StringComparison.OrdinalIgnoreCase)) return "Role";
        return string.Empty;
    }
}
