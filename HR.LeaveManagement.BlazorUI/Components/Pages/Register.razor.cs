using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Components.Shared;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Hosting;

namespace HR.LeaveManagement.BlazorUI.Components.Pages;

public partial class Register : ApiPageBase
{
    [Inject] private IWebHostEnvironment Environment { get; set; } = default!;

    private RegistrationModel model = new();
    private bool showPassword;
    private void TogglePassword() => showPassword = !showPassword;

    protected override Task OnInitializedAsync() => Task.CompletedTask;

    private Task RegisterAsync() => RunAsync(async () =>
    {
        if (!Accept(await Api.RegisterAsync(model))) return;
        model = new();
        showPassword = false;
    }, "Compte créé. Vous pouvez maintenant vous connecter.");
}
