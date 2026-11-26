using HR.LeaveManagement.Api.Validation;

using HR.LeaveManagement.Application.Features.LeaveType.Commands.CreateLeaveType;
using HR.LeaveManagement.Application.Features.LeaveType.Commands.DeleteLeaveType;
using HR.LeaveManagement.Application.Features.LeaveType.Commands.UpdateLeaveType;
using HR.LeaveManagement.Application.Features.LeaveType.Queries.GetAllLeaveTypes;
using HR.LeaveManagement.Application.Features.LeaveType.Queries.GetLeaveTypeDetails;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HR.LeaveManagement.Api.Controllers;

[ApiController]
[ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
[Route("api/[controller]")]
[Authorize]
public class LeaveTypesController : ControllerBase
{
    private readonly ISender _sender;

    public LeaveTypesController(ISender sender)
    {
        _sender = sender;
    }

    // GET: api/LeaveTypes
    [HttpGet]
    [ProducesResponseType(typeof(List<LeaveTypeDto>), 200)]
    public async Task<IActionResult> GetAll(
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetLeaveTypesQuery(),
            cancellationToken);

        return this.ToActionResult(result, value => Ok(value));
    }

    // GET: api/LeaveTypes/5
    [HttpGet("{id:int}", Name = "GetLeaveTypeById")]
    [ProducesResponseType(typeof(LeaveTypeDetailsDto), 200)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            new GetLeaveTypeDetailsQuery(id),
            cancellationToken);

        return this.ToActionResult(result, value => Ok(value));
    }

    // POST: api/LeaveTypes
    [HttpPost]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(201)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create(
        [FromBody] CreateLeaveTypeCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _sender.Send(
            command,
            cancellationToken);

        return this.ToActionResult(result, id => CreatedAtRoute(
            "GetLeaveTypeById",
            new { id },
            new { id }));
    }

    // PUT: api/LeaveTypes/5
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(204)]
    [ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Update(
        int id,
        [FromBody] UpdateLeaveTypeCommand command,
        CancellationToken cancellationToken)
    {
        if (id != command.Id)
        {
            return this.InvalidField("Id", "Route Id and command Id must match.");
        }

        var result = await _sender.Send(command, cancellationToken);

        return this.ToActionResult(result, _ => NoContent());
    }

    // DELETE: api/LeaveTypes/5
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Administrator")]
    [ProducesResponseType(204)]
    [ProducesResponseType(404)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        var command = new DeleteLeaveTypeCommand
        {
            Id = id
        };

        var result = await _sender.Send(command, cancellationToken);

        return this.ToActionResult(result, _ => NoContent());
    }
}
