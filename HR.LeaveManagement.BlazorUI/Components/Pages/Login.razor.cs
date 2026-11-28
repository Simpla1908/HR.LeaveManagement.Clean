using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Components.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;

namespace HR.LeaveManagement.BlazorUI.Components.Pages;

public partial class Login : ApiPageBase
{
    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private IWebHostEnvironment Environment { get; set; } = default!;

    private LoginModel model = new();
    private bool showPassword;
    protected override Task OnInitializedAsync()
    {
        if (Api.IsSignedIn) Navigation.NavigateTo("/");
        return Task.CompletedTask;
    }
    private void TogglePassword() => showPassword = !showPassword;
    private Task SignIn() => RunAsync(async () =>
    {
        if (!Accept(await Api.LoginAsync(model))) return;
        model.Password = "";
        Navigation.NavigateTo("/");
    });
}
