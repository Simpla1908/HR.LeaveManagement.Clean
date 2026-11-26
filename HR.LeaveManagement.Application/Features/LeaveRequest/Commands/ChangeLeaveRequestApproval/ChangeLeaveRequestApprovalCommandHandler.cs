using HR.LeaveManagement.Application.Common.Results;
using FluentValidation;
using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Application.Features.LeaveRequest.Shared;
using MediatR;


namespace HR.LeaveManagement.Application.Features.LeaveRequest.Commands.ChangeLeaveRequestApproval;

public sealed class ChangeLeaveRequestApprovalCommandHandler(
    ILeaveRequestRepository requests,
    ILeaveAllocationRepository allocations,
    IUserService user,
    IUnitOfWork unitOfWork,
    LeaveRequestNotification notification,
    IValidator<ChangeLeaveRequestApprovalCommand> validator)
    : IRequestHandler<ChangeLeaveRequestApprovalCommand, Result<Unit>>
{
    public async Task<Result<Unit>> Handle(ChangeLeaveRequestApprovalCommand request, CancellationToken cancellationToken)
    {
        // Vérifier les données avant de lancer le traitement métier.
        var validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result<Unit>.Invalid(validationResult.Errors);
        }

        if (!user.IsAdministrator)
        {
            return Result<Unit>.Forbidden();
        }

        var result = await unitOfWork.ExecuteAsync(async () =>
        {
            var entity = await requests.GetByIdAsync(request.Id);
            if (entity is null) return Result<string?>.NotFound(nameof(Domain.LeaveRequest), request.Id);
            if (!LeaveRequestRules.CanAccess(user, entity)) return Result<string?>.Forbidden();

            if (entity.Cancelled)
            {
                return Result<string?>.Invalid("Approved", "A cancelled request cannot be approved or rejected.");
            }

            // Une décision identique ne doit pas débiter ou restituer les jours à nouveau.
            if (entity.Approved == request.Approved)
            {
                return Result<string?>.Success(null);
            }

            var days = 0;
            if (request.Approved)
            {
                var duration = LeaveRequestRules.GetDays(entity.StartDate, entity.EndDate);
                if (!duration.IsSuccess) return Result<string?>.Invalid(duration.Errors);
                days = duration.Value;
            }

            if (request.Approved || entity.Approved == true)
            {
                var allocation = await allocations.GetUserAllocations(entity.RequestingEmployeeId, entity.LeaveTypeId, entity.StartDate.Year);
                if (allocation is null)
                    return Result<string?>.Invalid("LeaveTypeId", "No allocation exists for this leave type and year.");

                if (request.Approved)
                {
                    if (allocation.NumberOfDays < days)
                    {
                        return Result<string?>.Invalid("Approved", "Insufficient leave balance.");
                    }

                    allocation.NumberOfDays -= days;
                }
                else
                {
                    // Le rejet d'une demande approuvée restitue son débit exact.
                    allocation.NumberOfDays += entity.DeductedDays;
                }

                await allocations.UpdateAsync(allocation);
            }

            entity.DeductedDays = days;
            entity.Approved = request.Approved;
            await requests.UpdateAsync(entity);
            return Result<string?>.Success(entity.RequestingEmployeeId);
        }, cancellationToken);

        if (!result.IsSuccess) return result.Map(_ => Unit.Value);
        if (result.Value is not null)
        {
            await notification.SendAsync(result.Value, "Leave request approval updated");
        }
        return Result<Unit>.Success(Unit.Value);
    }
}
