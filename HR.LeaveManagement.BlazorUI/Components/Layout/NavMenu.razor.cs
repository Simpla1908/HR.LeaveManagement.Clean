using HR.LeaveManagement.BlazorUI.Contracts;
using HR.LeaveManagement.BlazorUI.Models;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Layout;

public partial class NavMenu : ComponentBase
{
    [Inject] private ILeaveApiClient Api { get; set; } = default!;
 [Parameter] public EventCallback OnNavigate { get; set; } 
}
