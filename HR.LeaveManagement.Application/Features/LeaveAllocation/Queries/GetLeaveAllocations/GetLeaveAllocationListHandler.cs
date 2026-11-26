using HR.LeaveManagement.Application.Common.Results;
using AutoMapper;
using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Application.Features.LeaveAllocation.Queries.GetLeaveAllocations;
using MediatR;

namespace HR.LeaveManagement.Application.Features.LeaveAllocations.Handlers.Queries
{
    public class GetLeaveAllocationListHandler : IRequestHandler<GetLeaveAllocationListQuery, Result<List<LeaveAllocationDto>>>
    {
        private readonly ILeaveAllocationRepository _leaveAllocationRepository;
        private readonly IMapper _mapper;
        private readonly IUserService _userService;

        public GetLeaveAllocationListHandler(ILeaveAllocationRepository leaveAllocationRepository,
             IMapper mapper, IUserService userService)
        {
            _leaveAllocationRepository = leaveAllocationRepository;
            _mapper = mapper;
            _userService = userService;
        }

        public async Task<Result<List<LeaveAllocationDto>>> Handle(GetLeaveAllocationListQuery request, CancellationToken cancellationToken)
        {
            // To Add later
            // - Get records for specific user
            // - Get allocations per employee

            var ownAllocations = request.IsLoggedInUser || !_userService.IsAdministrator;
            if (ownAllocations && string.IsNullOrEmpty(_userService.UserId)) return Result<List<LeaveAllocationDto>>.Forbidden();
            var leaveAllocations = ownAllocations
                ? await _leaveAllocationRepository.GetLeaveAllocationsWithDetails(_userService.UserId!)
                : await _leaveAllocationRepository.GetLeaveAllocationsWithDetails();
            var allocations = _mapper.Map<List<LeaveAllocationDto>>(leaveAllocations);

            return Result<List<LeaveAllocationDto>>.Success(allocations);
        }
    }
}
