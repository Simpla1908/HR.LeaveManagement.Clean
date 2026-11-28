using HR.LeaveManagement.BlazorUI.Contracts;
using HR.LeaveManagement.BlazorUI.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace HR.LeaveManagement.BlazorUI.Components.Layout;

public partial class MainLayout : LayoutComponentBase, IDisposable
{
    [Inject] private ILeaveApiClient Api { get; set; } = default!;
    [Inject] private NavigationManager Navigation { get; set; } = default!;

    private bool menuOpen;
    private string Initial => string.Concat((Api.User?.UserName ?? "?").Take(1)).ToUpperInvariant();
    protected override void OnInitialized() => Api.SessionChanged += OnSessionChanged;
    private void OnSessionChanged() => _ = InvokeAsync(StateHasChanged);
    private void CloseMenu() => menuOpen = false;
    private void HandleKeyDown(KeyboardEventArgs args) { if (args.Key == "Escape") CloseMenu(); }
    private void ToggleMenu() => menuOpen = !menuOpen;
    private void Logout() { Api.Logout(); Navigation.NavigateTo("/connexion"); }
    public void Dispose() => Api.SessionChanged -= OnSessionChanged;
}
