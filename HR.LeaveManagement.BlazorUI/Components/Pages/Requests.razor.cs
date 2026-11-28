using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Pages;

public partial class Requests : ApiPageBase
{
    [SupplyParameterFromQuery(Name = "saved")] public bool Saved { get; set; }
    private string? SaveFeedback => Success ?? (Saved ? "Votre demande a été enregistrée." : null);
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private List<LeaveRequestModel> requests = [];
    private LeaveRequestModel? target;
    private string search = "", status = "";
    private bool deleting;
    private List<LeaveRequestModel> Filtered => requests
        .Where(x => (status.Length == 0 || x.Status == status)
            && $"{x.LeaveType.Name} {x.Employee?.Email}".Contains(search, StringComparison.OrdinalIgnoreCase))
        .OrderByDescending(x => x.Id).ToList();

    protected override async Task LoadAsync()
    {
        var result = await Api.GetRequestsAsync();
        if (Accept(result)) requests = result.Value!;
    }

    private Task Refresh() => RunAsync(LoadAsync);
    private void Edit(LeaveRequestModel item) => Navigation.NavigateTo($"/demandes/{item.Id}/modifier");
    private Task Approve(int id, bool approved) => RunAsync(async () =>
    {
        if (Accept(await Api.ApproveAsync(id, approved))) await LoadAsync();
    }, "La décision a été enregistrée.");

    private void AskCancel(LeaveRequestModel item)
    {
        target = item;
        deleting = false;
    }

    private void AskDelete(LeaveRequestModel item)
    {
        target = item;
        deleting = true;
    }

    private void CancelConfirmation() => target = null;

    private Task Confirm() => RunAsync(async () =>
    {
        var id = target!.Id;
        target = null;
        var result = deleting ? await Api.DeleteRequestAsync(id) : await Api.CancelAsync(id);
        if (Accept(result)) await LoadAsync();
    }, "La demande a été mise à jour.");
}
