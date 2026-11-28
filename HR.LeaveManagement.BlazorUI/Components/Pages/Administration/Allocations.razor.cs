using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Pages.Administration;

public partial class Allocations : ApiPageBase
{
    [SupplyParameterFromQuery(Name = "saved")] public bool Saved { get; set; }
    private string? SaveFeedback => Success ?? (Saved ? "Les allocations ont été mises à jour." : null);
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private List<AllocationModel> allocations = [];
    private List<UserModel> users = [];
    private AllocationModel? deleteTarget;
    private string search = "";
    private int year;
    private bool IsAdmin => Api.User?.IsAdministrator == true;
    private List<AllocationModel> Filtered => allocations
        .Where(x => (year == 0 || x.Period == year)
            && $"{EmployeeName(x)} {x.LeaveType.Name}".Contains(search, StringComparison.OrdinalIgnoreCase))
        .OrderByDescending(x => x.Period).ThenBy(EmployeeName).ToList();

    private string EmployeeName(AllocationModel item) => users.FirstOrDefault(x => x.Id == item.EmployeeId)?.FullName
        ?? (item.EmployeeId == Api.User?.UserId ? Api.User.UserName : item.EmployeeId);

    protected override async Task LoadAsync()
    {
        var result = await Api.GetAllocationsAsync();
        if (!Accept(result)) return;
        allocations = result.Value!;
        if (IsAdmin)
        {
            var userResult = await Api.GetUsersAsync();
            if (Accept(userResult)) users = userResult.Value!;
        }
    }

    private Task Refresh() => RunAsync(LoadAsync);
    private void Edit(AllocationModel item) => Navigation.NavigateTo($"/allocations/{item.Id}/modifier");
    private void CancelDelete() => deleteTarget = null;

    private Task Delete() => RunAsync(async () =>
    {
        var id = deleteTarget!.Id;
        deleteTarget = null;
        if (Accept(await Api.DeleteAllocationAsync(id))) await LoadAsync();
    }, "L'allocation a été supprimée.");
}
