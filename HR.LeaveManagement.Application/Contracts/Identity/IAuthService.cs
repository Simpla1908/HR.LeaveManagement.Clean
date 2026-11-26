
using HR.LeaveManagement.Application.Models.Identity;
using HR.LeaveManagement.Application.Common.Results;

namespace HR.LeaveManagement.Application.Contracts.Identity;

public interface IAuthService
{
    Task<Result<AuthResponse>> Login(AuthRequest request);
    Task<Result<RegistrationResponse>> Register(
        RegistrationRequest request);
}
