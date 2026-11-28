using HR.LeaveManagement.BlazorUI.Models;

namespace HR.LeaveManagement.BlazorUI.Contracts;

// Contrat de présentation : les composants ne connaissent pas le transport HTTP.
public interface ILeaveApiClient
{
    CurrentUser? User { get; }
    bool IsSignedIn { get; }
    event Action? SessionChanged;
    Task<ApiResult<bool>> LoginAsync(LoginModel model);
    void Logout();
    Task<ApiResult<bool>> RegisterAsync(RegistrationModel model);
    Task<ApiResult<List<UserModel>>> GetUsersAsync();
    Task<ApiResult<bool>> SaveUserAsync(UserFormModel model);
    Task<ApiResult<bool>> DeleteUserAsync(string id);
    Task<ApiResult<List<LeaveTypeModel>>> GetTypesAsync();
    Task<ApiResult<LeaveTypeModel>> GetTypeAsync(int id);
    Task<ApiResult<bool>> CreateTypeAsync(LeaveTypeModel model);
    Task<ApiResult<bool>> SaveTypeAsync(LeaveTypeModel model);
    Task<ApiResult<bool>> DeleteTypeAsync(int id);
    Task<ApiResult<List<AllocationModel>>> GetAllocationsAsync();
    Task<ApiResult<AllocationModel>> GetAllocationAsync(int id);
    Task<ApiResult<bool>> AllocateAsync(int typeId);
    Task<ApiResult<bool>> SaveAllocationAsync(AllocationFormModel model);
    Task<ApiResult<bool>> DeleteAllocationAsync(int id);
    Task<ApiResult<List<LeaveRequestModel>>> GetRequestsAsync();
    Task<ApiResult<LeaveRequestModel>> GetRequestAsync(int id);
    Task<ApiResult<bool>> SaveRequestAsync(RequestFormModel model);
    Task<ApiResult<bool>> CancelAsync(int id);
    Task<ApiResult<bool>> DeleteRequestAsync(int id);
    Task<ApiResult<bool>> ApproveAsync(int id, bool approved);
}
