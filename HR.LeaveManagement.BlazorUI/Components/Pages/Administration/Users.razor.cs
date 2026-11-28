using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Pages.Administration;

public partial class Users : ApiPageBase
{
    private List<UserModel> users = [];
    private UserFormModel? form;
    private UserModel? deleteTarget;
    private string search = "", roleFilter = "";
    private List<UserModel> Filtered => users.Where(x => (roleFilter.Length == 0 || x.Role == roleFilter)
        && $"{x.FullName} {x.Email} {x.UserName}".Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
    protected override async Task LoadAsync()
    {
        var result = await Api.GetUsersAsync();
        if (Accept(result)) users = result.Value!;
    }
    private Task Refresh() => RunAsync(LoadAsync);
    private void NewUser() => form = new();
    private void Close() => form = null;
    private void CancelDelete() => deleteTarget = null;
    private void Edit(UserModel item) => form = new() { Id = item.Id, FirstName = item.FirstName, LastName = item.LastName, UserName = item.UserName, Email = item.Email, Role = item.Role };
    private Task Save() => RunAsync(async () => { if (!Accept(await Api.SaveUserAsync(form!))) return; form = null; await LoadAsync(); }, "Le profil utilisateur a été enregistré.");
    private Task Delete() => RunAsync(async () => { var id = deleteTarget!.Id; deleteTarget = null; if (!Accept(await Api.DeleteUserAsync(id))) return; if (form?.Id == id) form = null; await LoadAsync(); }, "Le compte a été supprimé.");
}
