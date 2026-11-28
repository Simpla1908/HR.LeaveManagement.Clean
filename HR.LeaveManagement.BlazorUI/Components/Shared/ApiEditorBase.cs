using HR.LeaveManagement.BlazorUI.Models;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Shared;

// Cycle de présentation commun aux pages de création et de modification.
public abstract class ApiEditorBase : ApiPageBase
{
    [Inject] protected NavigationManager Navigation { get; set; } = default!;
    [Parameter] public int? Id { get; set; }
    protected bool IsEditing => Id.HasValue;
    protected bool IsReady { get; set; }
    protected abstract string ListUrl { get; }

    protected override Task OnInitializedAsync() => Task.CompletedTask;

    protected override async Task OnParametersSetAsync()
    {
        IsReady = false;
        if (Api.IsSignedIn) await RunAsync(LoadAsync);
    }

    protected abstract Task<ApiResult<bool>> SaveAsync();

    protected Task Save() => RunAsync(async () =>
    {
        if (Accept(await SaveAsync()))
            Navigation.NavigateTo($"{ListUrl}?saved=true");
    });

    protected void Cancel() => Navigation.NavigateTo(ListUrl);
}
