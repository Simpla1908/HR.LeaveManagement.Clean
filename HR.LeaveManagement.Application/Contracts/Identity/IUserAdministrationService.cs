using HR.LeaveManagement.Application.Models.Identity;
using HR.LeaveManagement.Application.Common.Results;
using MediatR;

namespace HR.LeaveManagement.Application.Contracts.Identity;

public interface IUserAdministrationService
{
    Task<Result<List<UserSummary>>> GetAllAsync(CancellationToken cancellationToken);
    Task<Result<string>> CreateAsync(CreateUserRequest request);
    Task<Result<Unit>> UpdateAsync(string id, UserDetailsRequest request);
    Task<Result<Unit>> DeleteAsync(string id);
}
