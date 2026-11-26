using HR.LeaveManagement.Application.Common.Results;

using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveType.Commands.UpdateLeaveType;

public class UpdateLeaveTypeCommand : IRequest<Result<Unit>>
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int DefaultDays { get; set; }
}
