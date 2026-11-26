using HR.LeaveManagement.Application.Common.Results;
using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveRequest.Commands.ChangeLeaveRequestApproval
{
    public class ChangeLeaveRequestApprovalCommand : IRequest<Result<Unit>>
    {
        public int Id { get; set; }

        public bool Approved { get; set; }
    }
}
