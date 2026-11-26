using HR.LeaveManagement.Application.Common.Results;

using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveType.Queries.GetAllLeaveTypes;

public record GetLeaveTypesQuery : IRequest<Result<List<LeaveTypeDto>>>;
