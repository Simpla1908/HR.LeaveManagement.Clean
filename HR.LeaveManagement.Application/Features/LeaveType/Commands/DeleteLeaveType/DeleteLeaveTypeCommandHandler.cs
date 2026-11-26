using HR.LeaveManagement.Application.Common.Results;

using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Domain;
using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveType.Commands.DeleteLeaveType;


public class DeleteLeaveTypeCommandHandler
    : IRequestHandler<DeleteLeaveTypeCommand, Result<Unit>>
{
    private readonly ILeaveTypeRepository _repository;

    public DeleteLeaveTypeCommandHandler(
        ILeaveTypeRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<Unit>> Handle(
        DeleteLeaveTypeCommand request,
        CancellationToken cancellationToken)
    {
        var leaveType = await _repository.GetByIdAsync(request.Id);

        if (leaveType is null)
        {
            return Result<Unit>.NotFound(nameof(LeaveType),
                request.Id);
        }

        if (await _repository.IsInUseAsync(request.Id))
        {
            return Result<Unit>.Invalid("Id", "Ce type de congé est utilisé par des demandes ou des allocations et ne peut pas être supprimé.");
        }

        await _repository.DeleteAsync(leaveType);

        return Result<Unit>.Success(Unit.Value);
    }
}
