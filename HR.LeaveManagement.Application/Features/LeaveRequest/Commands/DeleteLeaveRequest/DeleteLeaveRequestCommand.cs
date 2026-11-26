using HR.LeaveManagement.Application.Common.Results;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace HR.LeaveManagement.Application.Features.LeaveRequest.Commands.DeleteLeaveRequest
{
    public class DeleteLeaveRequestCommand : IRequest<Result<Unit>>
    {
        public int Id { get; set; }
    }
}
