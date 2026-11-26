using HR.LeaveManagement.Application.Common.Results;
using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveRequest.Commands.CancelLeaveRequest;

public class CancelLeaveRequestCommand : IRequest<Result<Unit>>
{
    public int Id { get; set; }
}
