using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Pages;

public partial class Counter : ComponentBase
{
    private int currentCount = 0;

    private void IncrementCount()
    {
        currentCount++;
    }
}
