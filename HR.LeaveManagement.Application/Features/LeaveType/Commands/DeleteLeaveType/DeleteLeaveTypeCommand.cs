using HR.LeaveManagement.Application.Common.Results;

using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveType.Commands.DeleteLeaveType;

public class DeleteLeaveTypeCommand : IRequest<Result<Unit>>
{
    public int Id { get; set; }
}
