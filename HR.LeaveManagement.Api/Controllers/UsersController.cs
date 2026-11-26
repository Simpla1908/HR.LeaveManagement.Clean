using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Api.Validation;
using HR.LeaveManagement.Application.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HR.LeaveManagement.Api.Controllers;

[ApiController]
[ProducesResponseType(typeof(ValidationErrorResponse), StatusCodes.Status400BadRequest)]
[Route("api/users")]
[Authorize(Roles = "Administrator")]
public class UsersController(IUserAdministrationService users) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await users.GetAllAsync(cancellationToken);
        return this.ToActionResult(result, value => Ok(value));
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserRequest request)
    {
        var result = await users.CreateAsync(request);
        return this.ToActionResult(result, id => StatusCode(StatusCodes.Status201Created, new { id }));
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, UserDetailsRequest request)
    {
        var result = await users.UpdateAsync(id, request);
        return this.ToActionResult(result, _ => NoContent());
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        var result = await users.DeleteAsync(id);
        return this.ToActionResult(result, _ => NoContent());
    }
}
