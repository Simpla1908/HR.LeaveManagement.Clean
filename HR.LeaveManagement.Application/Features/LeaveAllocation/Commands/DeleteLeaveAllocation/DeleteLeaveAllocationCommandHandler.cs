using HR.LeaveManagement.Application.Common.Results;
using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Application.Features.LeaveAllocations.Requests.Commands;
using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveAllocations.Handlers.Commands;

public sealed class DeleteLeaveAllocationCommandHandler(
    ILeaveAllocationRepository allocations, ILeaveRequestRepository requests, IUserService user, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteLeaveAllocationCommand, Result<Unit>>
{
    public async Task<Result<Unit>> Handle(DeleteLeaveAllocationCommand request, CancellationToken cancellationToken)
    {
        if (!user.IsAdministrator) return Result<Unit>.Forbidden();
        return await unitOfWork.ExecuteAsync(async () =>
        {
            var entity = await allocations.GetByIdAsync(request.Id);
            if (entity is null) return Result<Unit>.NotFound("LeaveAllocation", request.Id);
            var employeeRequests = await requests.GetLeaveRequestsWithDetails(entity.EmployeeId);
            if (employeeRequests.Any(x => x.LeaveTypeId == entity.LeaveTypeId && x.StartDate.Year == entity.Period &&
                    x.Approved == true && !x.Cancelled))
                return Result<Unit>.Invalid("Id", "Cancel approved requests before deleting their allocation.");
            await allocations.DeleteAsync(entity);
            return Result<Unit>.Success(Unit.Value);
        }, cancellationToken);
    }
}
