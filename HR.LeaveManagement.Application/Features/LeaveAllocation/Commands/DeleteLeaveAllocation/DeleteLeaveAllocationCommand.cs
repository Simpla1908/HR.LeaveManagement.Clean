using HR.LeaveManagement.Application.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace HR.LeaveManagement.Application.Features.LeaveAllocations.Requests.Commands
{
    public class DeleteLeaveAllocationCommand : IRequest<Result<Unit>>
    {
        public int Id { get; set; }
    }
}
