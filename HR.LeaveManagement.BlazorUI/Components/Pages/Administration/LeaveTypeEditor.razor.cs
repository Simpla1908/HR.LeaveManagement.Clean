using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Pages.Administration;

public partial class LeaveTypeEditor : ApiEditorBase
{
    protected override string ListUrl => "/types-conge";
    private string Title => IsEditing ? "Modifier le type de congé" : "Créer un type de congé";
    private LeaveTypeModel form = new();

    protected override async Task LoadAsync()
    {
        form = new();
        if (Id is int id)
        {
            var result = await Api.GetTypeAsync(id);
            if (!Accept(result)) return;
            var item = result.Value!;
            form = new() { Id = item.Id, Name = item.Name, DefaultDays = item.DefaultDays };
        }
        IsReady = true;
    }

    protected override Task<ApiResult<bool>> SaveAsync() => Api.SaveTypeAsync(form);
}
