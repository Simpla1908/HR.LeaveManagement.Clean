using HR.LeaveManagement.Application.Common.Results;
using HR.LeaveManagement.Application.DTOs;
using HR.LeaveManagement.Application.DTOs.LeaveRequest;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace HR.LeaveManagement.Application.Features.LeaveRequest.Queries.GetLeaveRequestList
{
    public class GetLeaveRequestListQuery : IRequest<Result<List<LeaveRequestListDto>>>
    {
        public bool IsLoggedInUser { get; set; }
    }
}
