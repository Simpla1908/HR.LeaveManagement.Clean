using HR.LeaveManagement.Application.Common.Results;

using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveType.Queries.GetLeaveTypeDetails;

public record GetLeaveTypeDetailsQuery(int Id)
    : IRequest<Result<LeaveTypeDetailsDto>>;
