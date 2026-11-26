using HR.LeaveManagement.Application.Common.Results;

using AutoMapper;
using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Domain;
using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveType.Queries.GetLeaveTypeDetails;

public class GetLeaveTypeDetailsQueryHandler
    : IRequestHandler<GetLeaveTypeDetailsQuery, Result<LeaveTypeDetailsDto>>
{
    private readonly IMapper _mapper;
    private readonly ILeaveTypeRepository _leaveTypeRepository;

    public GetLeaveTypeDetailsQueryHandler(
        IMapper mapper,
        ILeaveTypeRepository leaveTypeRepository)
    {
        _mapper = mapper;
        _leaveTypeRepository = leaveTypeRepository;
    }

    public async Task<Result<LeaveTypeDetailsDto>> Handle(
        GetLeaveTypeDetailsQuery request,
        CancellationToken cancellationToken)
    {
        var leaveType = await _leaveTypeRepository
            .GetByIdAsync(request.Id);

        if (leaveType == null)
        {
            return Result<LeaveTypeDetailsDto>.NotFound(
                nameof(LeaveType),
                request.Id);
        }

        return Result<LeaveTypeDetailsDto>.Success(_mapper.Map<LeaveTypeDetailsDto>(leaveType));
    }
}
