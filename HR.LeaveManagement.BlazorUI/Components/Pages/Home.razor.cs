using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Pages;

public partial class Home : ApiPageBase
{
    private List<AllocationModel> allocations = [];
    private List<LeaveRequestModel> requests = [];
    private List<LeaveTypeModel> types = [];
    protected override async Task LoadAsync()
    {
        var allocationResult = await Api.GetAllocationsAsync();
        if (!Accept(allocationResult)) return;
        allocations = allocationResult.Value!;
        var requestResult = await Api.GetRequestsAsync();
        if (!Accept(requestResult)) return;
        requests = requestResult.Value!;
        var typeResult = await Api.GetTypesAsync();
        if (Accept(typeResult)) types = typeResult.Value!;
    }
}
