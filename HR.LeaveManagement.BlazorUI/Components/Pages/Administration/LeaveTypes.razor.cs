using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Pages.Administration;

public partial class LeaveTypes : ApiPageBase
{
    [SupplyParameterFromQuery(Name = "saved")] public bool Saved { get; set; }
    private string? SaveFeedback => Success ?? (Saved ? "Le type de congé a été enregistré." : null);
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private List<LeaveTypeModel> types = [];
    private LeaveTypeModel? deleteTarget;
    private string search = "";
    private List<LeaveTypeModel> Filtered => types
        .Where(x => x.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
        .OrderBy(x => x.Name).ToList();

    protected override async Task LoadAsync()
    {
        var result = await Api.GetTypesAsync();
        if (Accept(result)) types = result.Value!;
    }

    private Task Refresh() => RunAsync(LoadAsync);
    private void Edit(LeaveTypeModel item) => Navigation.NavigateTo($"/types-conge/{item.Id}/modifier");
    private void CancelDelete() => deleteTarget = null;

    private Task Delete() => RunAsync(async () =>
    {
        var id = deleteTarget!.Id;
        deleteTarget = null;
        if (Accept(await Api.DeleteTypeAsync(id))) await LoadAsync();
    }, "Le type de congé a été supprimé.");
}
