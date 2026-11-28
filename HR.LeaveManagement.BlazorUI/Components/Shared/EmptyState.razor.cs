using HR.LeaveManagement.BlazorUI.Models;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Shared;

public partial class EmptyState : ComponentBase
{
    [Parameter] public string Title { get; set; } = "Aucun résultat";
    [Parameter] public string Description { get; set; } = "Essayez un autre filtre.";
    [Parameter] public string Icon { get; set; } = "search";
    [Parameter] public RenderFragment? ChildContent { get; set; }
}
