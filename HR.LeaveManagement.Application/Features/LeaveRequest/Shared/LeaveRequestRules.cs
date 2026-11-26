using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Application.Common.Results;

namespace HR.LeaveManagement.Application.Features.LeaveRequest.Shared;

public static class LeaveRequestRules
{
    public static Result<int> GetDays(DateTime start, DateTime end)
    {
        if (end.Date < start.Date)
        {
            return Result<int>.Invalid("EndDate", "End date must be on or after start date.");
        }

        if (start.Year != end.Year)
        {
            return Result<int>.Invalid("EndDate", "A leave request must stay within one calendar year.");
        }

        // Les deux dates sont incluses ; les heures ne changent pas le résultat.
        return Result<int>.Success((end.Date - start.Date).Days + 1);
    }

    public static bool CanAccess(IUserService user, Domain.LeaveRequest request) =>
        !string.IsNullOrEmpty(user.UserId)
        && (user.IsAdministrator || request.RequestingEmployeeId == user.UserId);
}
