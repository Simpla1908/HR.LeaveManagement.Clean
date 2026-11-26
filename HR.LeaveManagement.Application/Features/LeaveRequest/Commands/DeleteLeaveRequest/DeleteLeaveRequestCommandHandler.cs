using HR.LeaveManagement.Application.Common.Results;
using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Application.Features.LeaveRequest.Shared;
using MediatR;


namespace HR.LeaveManagement.Application.Features.LeaveRequest.Commands.DeleteLeaveRequest;

public sealed class DeleteLeaveRequestCommandHandler(
    ILeaveRequestRepository requests,
    IUserService user,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteLeaveRequestCommand, Result<Unit>>
{
    public async Task<Result<Unit>> Handle(DeleteLeaveRequestCommand request, CancellationToken cancellationToken)
    {
        if (!user.IsAdministrator)
        {
            return Result<Unit>.Forbidden();
        }

        return await unitOfWork.ExecuteAsync(async () =>
        {
            var entity = await requests.GetByIdAsync(request.Id);
            if (entity is null) return Result<Unit>.NotFound(nameof(Domain.LeaveRequest), request.Id);
            if (!LeaveRequestRules.CanAccess(user, entity)) return Result<Unit>.Forbidden();

            if (entity.Approved == true && !entity.Cancelled)
            {
                return Result<Unit>.Invalid("Id", "Cancel an approved request before deleting it.");
            }

            await requests.DeleteAsync(entity);
            return Result<Unit>.Success(Unit.Value);
        }, cancellationToken);
    }
}
