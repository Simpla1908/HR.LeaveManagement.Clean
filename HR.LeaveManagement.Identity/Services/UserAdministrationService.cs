using HR.LeaveManagement.Application.Contracts.Identity;
using HR.LeaveManagement.Application.Common.Results;
using HR.LeaveManagement.Application.Common.Validation;
using HR.LeaveManagement.Application.Contracts.Persistence;
using HR.LeaveManagement.Application.Models.Identity;
using HR.LeaveManagement.Identity.DbContext;
using HR.LeaveManagement.Identity.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MediatR;

namespace HR.LeaveManagement.Identity.Services;

public sealed class UserAdministrationService(
    UserManager<ApplicationUser> users,
    HrLeaveManagementIdentityDbContext context,
    IUserService currentUser,
    ILeaveRequestRepository requests,
    ILeaveAllocationRepository allocations) : IUserAdministrationService
{
    public async Task<Result<List<UserSummary>>> GetAllAsync(CancellationToken cancellationToken)
    {
        if (!currentUser.IsAdministrator) return Result<List<UserSummary>>.Forbidden();
        var accounts = await users.Users.OrderBy(x => x.LastName).ThenBy(x => x.FirstName)
            .ToListAsync(cancellationToken);
        var result = new List<UserSummary>();
        foreach (var account in accounts)
        {
            var roles = await users.GetRolesAsync(account);
            result.Add(new UserSummary
            {
                Id = account.Id, FirstName = account.FirstName, LastName = account.LastName,
                UserName = account.UserName ?? "", Email = account.Email ?? "",
                Role = roles.Contains("Administrator") ? "Administrator" : "Employee"
            });
        }
        return Result<List<UserSummary>>.Success(result);
    }

    public async Task<Result<string>> CreateAsync(CreateUserRequest request)
    {
        if (!currentUser.IsAdministrator) return Result<string>.Forbidden();
        var errors = RequestValidation.GetErrors(request);
        if (errors.Count > 0) return Result<string>.Invalid(errors);
        await using var transaction = await context.Database.BeginTransactionAsync();
        var account = new ApplicationUser
        {
            FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(),
            Email = request.Email.Trim(), UserName = request.UserName.Trim()
        };
        var created = await users.CreateAsync(account, request.Password);
        if (!created.Succeeded) return Invalid<string>(created);
        var assigned = await users.AddToRoleAsync(account, request.Role);
        if (!assigned.Succeeded) return Invalid<string>(assigned);
        await transaction.CommitAsync();
        return Result<string>.Success(account.Id);
    }

    public async Task<Result<Unit>> UpdateAsync(string id, UserDetailsRequest request)
    {
        if (!currentUser.IsAdministrator) return Result<Unit>.Forbidden();
        var errors = RequestValidation.GetErrors(request);
        if (errors.Count > 0) return Result<Unit>.Invalid(errors);
        var account = await users.FindByIdAsync(id);
        if (account is null) return Result<Unit>.NotFound("User", id);
        var roles = await users.GetRolesAsync(account);
        // Les anciens comptes peuvent porter les deux rôles : choisir Employee doit retirer Administrator.
        var roleChanged = !roles.Contains(request.Role)
            || (request.Role == "Employee" && roles.Contains("Administrator"));
        if (id == currentUser.UserId && request.Role != "Administrator")
        {
            return Result<Unit>.Invalid("Role", "Vous ne pouvez pas retirer votre propre rôle administrateur.");
        }

        await using var transaction = await context.Database.BeginTransactionAsync();
        account.FirstName = request.FirstName.Trim();
        account.LastName = request.LastName.Trim();
        account.UserName = request.UserName.Trim();
        account.Email = request.Email.Trim();
        var updated = await users.UpdateAsync(account);
        if (!updated.Succeeded) return Invalid<Unit>(updated);
        if (roleChanged)
        {
            var removed = await users.RemoveFromRolesAsync(account, roles);
            if (!removed.Succeeded) return Invalid<Unit>(removed);
            var assigned = await users.AddToRoleAsync(account, request.Role);
            if (!assigned.Succeeded) return Invalid<Unit>(assigned);
            // Un ancien jeton ne doit pas conserver les permissions du rôle retiré.
            var stamped = await users.UpdateSecurityStampAsync(account);
            if (!stamped.Succeeded) return Invalid<Unit>(stamped);
        }
        await transaction.CommitAsync();
        return Result<Unit>.Success(Unit.Value);
    }

    public async Task<Result<Unit>> DeleteAsync(string id)
    {
        if (!currentUser.IsAdministrator) return Result<Unit>.Forbidden();
        if (id == currentUser.UserId)
        {
            return Result<Unit>.Invalid("Id", "Vous ne pouvez pas supprimer votre propre compte.");
        }
        var account = await users.FindByIdAsync(id);
        if (account is null) return Result<Unit>.NotFound("User", id);
        if ((await requests.GetLeaveRequestsWithDetails(id)).Count > 0 ||
            (await allocations.GetLeaveAllocationsWithDetails(id)).Count > 0)
        {
            return Result<Unit>.Invalid("Id", "Cet utilisateur possède des demandes ou des allocations. Supprimez d'abord ces données pour conserver la cohérence de l'historique.");
        }
        var deleted = await users.DeleteAsync(account);
        return deleted.Succeeded ? Result<Unit>.Success(Unit.Value) : Invalid<Unit>(deleted);
    }

    private Result<T> Invalid<T>(IdentityResult result)
    {
        // A returned failure must not leave modified accounts tracked for a later save.
        context.ChangeTracker.Clear();
        return Result<T>.Invalid(result.GetErrors());
    }


}
