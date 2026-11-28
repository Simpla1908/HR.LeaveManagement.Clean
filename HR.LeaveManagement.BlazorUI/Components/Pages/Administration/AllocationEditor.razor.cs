using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Pages.Administration;

public partial class AllocationEditor : ApiEditorBase
{
    protected override string ListUrl => "/allocations";
    private string Title => IsEditing ? "Ajuster le solde" : "Attribuer les quotas";
    private AllocationFormModel form = new();
    private List<LeaveTypeModel> types = [];
    private string editingEmployee = "", editingType = "";

    protected override async Task LoadAsync()
    {
        form = new() { Period = DateTime.UtcNow.Year };
        if (Id is int id)
        {
            var result = await Api.GetAllocationAsync(id);
            if (!Accept(result)) return;
            var item = result.Value!;
            if (item.Period < DateTime.UtcNow.Year)
                throw new InvalidOperationException("Seuls les soldes de l'année courante ou future peuvent être ajustés.");
            form = new() { Id = item.Id, LeaveTypeId = item.LeaveTypeId, Period = item.Period, NumberOfDays = item.NumberOfDays };
            editingType = item.LeaveType.Name;
            var users = await Api.GetUsersAsync();
            if (!Accept(users)) return;
            editingEmployee = users.Value!.FirstOrDefault(x => x.Id == item.EmployeeId)?.FullName ?? item.EmployeeId;
        }
        else
        {
            var result = await Api.GetTypesAsync();
            if (!Accept(result)) return;
            types = result.Value!;
        }
        IsReady = true;
    }

    protected override Task<ApiResult<bool>> SaveAsync() => IsEditing
        ? Api.SaveAllocationAsync(form)
        : Api.AllocateAsync(form.LeaveTypeId);
}
