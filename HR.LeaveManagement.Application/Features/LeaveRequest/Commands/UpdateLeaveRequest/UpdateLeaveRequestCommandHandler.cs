using HR.LeaveManagement.Application.Common.Results;
using AutoMapper;
using FluentValidation;
using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Application.Features.LeaveRequest.Shared;
using MediatR;


namespace HR.LeaveManagement.Application.Features.LeaveRequest.Commands.UpdateLeaveRequest;

public sealed class UpdateLeaveRequestCommandHandler(
    ILeaveRequestRepository requests,
    ILeaveAllocationRepository allocations,
    IUserService user,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    LeaveRequestNotification notification,
    IValidator<UpdateLeaveRequestCommand> validator)
    : IRequestHandler<UpdateLeaveRequestCommand, Result<Unit>>
{
    public async Task<Result<Unit>> Handle(UpdateLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        // Vérifier les données avant de lancer le traitement métier.
        var validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result<Unit>.Invalid(validationResult.Errors);
        }

        var result = await unitOfWork.ExecuteAsync(async () =>
        {
            var entity = await requests.GetByIdAsync(request.Id);
            if (entity is null) return Result<string>.NotFound(nameof(Domain.LeaveRequest), request.Id);
            if (!LeaveRequestRules.CanAccess(user, entity)) return Result<string>.Forbidden();

            if (entity.Approved.HasValue || entity.Cancelled)
            {
                return Result<string>.Invalid("Id", "Only pending requests can be edited.");
            }

            if (request.Cancelled)
            {
                return Result<string>.Invalid("Cancelled", "Use the cancellation action to cancel a request.");
            }

            var days = LeaveRequestRules.GetDays(request.StartDate, request.EndDate);
            if (!days.IsSuccess) return Result<string>.Invalid(days.Errors);
            var allocation = await allocations.GetUserAllocations(entity.RequestingEmployeeId, request.LeaveTypeId, request.StartDate.Year);
            if (allocation is null)
                return Result<string>.Invalid("LeaveTypeId", "No allocation exists for this leave type and year.");

            if (days.Value > allocation.NumberOfDays)
            {
                return Result<string>.Invalid("EndDate", "Insufficient leave balance.");
            }

            mapper.Map(request, entity);
            await requests.UpdateAsync(entity);
            return Result<string>.Success(entity.RequestingEmployeeId);
        }, cancellationToken);

        if (!result.IsSuccess) return result.Map(_ => Unit.Value);
        await notification.SendAsync(result.Value!, "Leave request updated");
        return Result<Unit>.Success(Unit.Value);
    }
}
