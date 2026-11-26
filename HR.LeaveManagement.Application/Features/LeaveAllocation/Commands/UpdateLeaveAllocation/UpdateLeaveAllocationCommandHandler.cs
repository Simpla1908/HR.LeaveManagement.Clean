using HR.LeaveManagement.Application.Common.Results;
using FluentValidation;
using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Application.Features.LeaveAllocations.Requests.Commands;
using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveAllocations.Handlers.Commands;

public sealed class UpdateLeaveAllocationCommandHandler(
    ILeaveAllocationRepository allocations, IUserService user, IUnitOfWork unitOfWork,
    IValidator<UpdateLeaveAllocationCommand> validator)
    : IRequestHandler<UpdateLeaveAllocationCommand, Result<Unit>>
{
    public async Task<Result<Unit>> Handle(UpdateLeaveAllocationCommand request, CancellationToken cancellationToken)
    {
        // Vérifier les données avant de lancer le traitement métier.
        var validationResult = await validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return Result<Unit>.Invalid(validationResult.Errors);
        }

        if (!user.IsAdministrator) return Result<Unit>.Forbidden();
        return await unitOfWork.ExecuteAsync(async () =>
        {
            var entity = await allocations.GetByIdAsync(request.Id);
            if (entity is null) return Result<Unit>.NotFound("LeaveAllocation", request.Id);
            if (entity.LeaveTypeId != request.LeaveTypeId)
                return Result<Unit>.Invalid("LeaveTypeId", "An existing allocation cannot be moved to another leave type or year.");
            if (entity.Period != request.Period)
                return Result<Unit>.Invalid("Period", "An existing allocation cannot be moved to another leave type or year.");
            entity.NumberOfDays = request.NumberOfDays;
            await allocations.UpdateAsync(entity);
            return Result<Unit>.Success(Unit.Value);
        }, cancellationToken);
    }
}
