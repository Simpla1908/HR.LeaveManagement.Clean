using HR.LeaveManagement.Application.Common.Results;
using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Application.Features.LeaveRequest.Shared;
using MediatR;


namespace HR.LeaveManagement.Application.Features.LeaveRequest.Commands.CancelLeaveRequest;

public sealed class CancelLeaveRequestCommandHandler(
    ILeaveRequestRepository requests,
    ILeaveAllocationRepository allocations,
    IUserService user,
    IUnitOfWork unitOfWork,
    LeaveRequestNotification notification)
    : IRequestHandler<CancelLeaveRequestCommand, Result<Unit>>
{
    public async Task<Result<Unit>> Handle(CancelLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        var result = await unitOfWork.ExecuteAsync(async () =>
        {
            var entity = await requests.GetByIdAsync(request.Id);
            if (entity is null) return Result<string?>.NotFound(nameof(Domain.LeaveRequest), request.Id);
            if (!LeaveRequestRules.CanAccess(user, entity)) return Result<string?>.Forbidden();

            // Ne pas restituer les jours une deuxième fois.
            if (entity.Cancelled)
            {
                return Result<string?>.Success(null);
            }

            if (entity.Approved == true)
            {
                var allocation = await allocations.GetUserAllocations(entity.RequestingEmployeeId, entity.LeaveTypeId, entity.StartDate.Year);
                if (allocation is null)
                    return Result<string?>.Invalid("LeaveTypeId", "No allocation exists for this leave type and year.");
                allocation.NumberOfDays += entity.DeductedDays;
                await allocations.UpdateAsync(allocation);
            }

            entity.DeductedDays = 0;
            entity.Cancelled = true;
            await requests.UpdateAsync(entity);
            return Result<string?>.Success(entity.RequestingEmployeeId);
        }, cancellationToken);

        if (!result.IsSuccess) return result.Map(_ => Unit.Value);
        if (result.Value is not null)
        {
            await notification.SendAsync(result.Value, "Leave request cancelled");
        }
        return Result<Unit>.Success(Unit.Value);
    }
}
