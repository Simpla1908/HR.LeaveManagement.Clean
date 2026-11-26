using HR.LeaveManagement.Application.Common.Results;
using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveAllocation.Queries.GetLeaveAllocations;

public class GetLeaveAllocationListQuery : IRequest<Result<List<LeaveAllocationDto>>>
{
    public bool IsLoggedInUser { get; set; }
}
