using HR.LeaveManagement.Application.Common.Results;
using AutoMapper;
using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Application.Features.LeaveRequest.Queries.GetLeaveRequestDetail;
using HR.LeaveManagement.Application.Features.LeaveRequest.Shared;
using HR.LeaveManagement.Application.Features.LeaveRequests.Requests.Queries;
using HR.LeaveManagement.Domain;
using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveRequests.Handlers.Queries
{
    public class GetLeaveRequestDetailQueryHandler : IRequestHandler<GetLeaveRequestDetailQuery, Result<LeaveRequestDetailsDto>>
    {
        private readonly ILeaveRequestRepository _leaveRequestRepository;
        private readonly IMapper _mapper;
        private readonly IUserService _userService;

        public GetLeaveRequestDetailQueryHandler(ILeaveRequestRepository leaveRequestRepository,
            IMapper mapper, IUserService userService)
        {
            _leaveRequestRepository = leaveRequestRepository;
            _mapper = mapper;
            this._userService = userService;
        }
        public async Task<Result<LeaveRequestDetailsDto>> Handle(GetLeaveRequestDetailQuery request, CancellationToken cancellationToken)
        {
            var entity = await _leaveRequestRepository.GetLeaveRequestWithDetails(request.Id);
            if (entity is null) return Result<LeaveRequestDetailsDto>.NotFound(nameof(LeaveRequest), request.Id);
            if (!LeaveRequestRules.CanAccess(_userService, entity)) return Result<LeaveRequestDetailsDto>.Forbidden();
            var leaveRequest = _mapper.Map<LeaveRequestDetailsDto>(entity);

            if (leaveRequest == null)
                return Result<LeaveRequestDetailsDto>.NotFound(nameof(LeaveRequest), request.Id);

            // Add Employee details as needed
            leaveRequest.Employee = await _userService.GetEmployee(leaveRequest.RequestingEmployeeId);

            return Result<LeaveRequestDetailsDto>.Success(leaveRequest);
        }
    }
}
