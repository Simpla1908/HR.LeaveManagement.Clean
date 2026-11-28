using HR.LeaveManagement.BlazorUI.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace HR.LeaveManagement.BlazorUI.Components.Shared;

public partial class ConfirmDialog : ComponentBase
{
    [Inject] private IJSRuntime JS { get; set; } = default!;

    [Parameter] public string Title { get; set; } = "Supprimer cet élément ?";
    [Parameter] public string Description { get; set; } = "Cette action est définitive.";
    [Parameter] public bool Busy { get; set; }
    [Parameter] public string ConfirmText { get; set; } = "Confirmer la suppression";
    [Parameter] public EventCallback OnConfirm { get; set; }
    [Parameter] public EventCallback OnCancel { get; set; }
    private ElementReference dialog;
    private readonly string titleId = $"confirm-title-{Guid.NewGuid():N}";
    private readonly string descriptionId = $"confirm-description-{Guid.NewGuid():N}";
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender) await JS.InvokeVoidAsync("leaveUi.openDialog", dialog);
    }
    private async Task OnKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Escape" && !Busy) await OnCancel.InvokeAsync();
    }
}
