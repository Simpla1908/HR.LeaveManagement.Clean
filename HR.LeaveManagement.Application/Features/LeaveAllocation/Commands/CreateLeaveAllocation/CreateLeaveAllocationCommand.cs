using HR.LeaveManagement.Application.Common.Results;
using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveAllocations.Requests.Commands;

public class CreateLeaveAllocationCommand : IRequest<Result<Unit>>
{
    public int LeaveTypeId { get; set; }
}
