using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace HR.LeaveManagement.BlazorUI.Components.Pages;

public partial class RequestEditor : ApiEditorBase
{
    protected override string ListUrl => "/demandes";
    private string Title => IsEditing ? "Modifier la demande" : "Nouvelle demande";
    private RequestFormModel form = new();
    private List<LeaveTypeModel> types = [];

    protected override async Task LoadAsync()
    {
        form = new();
        var typeResult = await Api.GetTypesAsync();
        if (!Accept(typeResult)) return;
        types = typeResult.Value!;
        if (Id is int id)
        {
            var result = await Api.GetRequestAsync(id);
            if (!Accept(result)) return;
            var item = result.Value!;
            if (item.Cancelled || item.Approved.HasValue)
                throw new InvalidOperationException("Seules les demandes en attente peuvent être modifiées.");
            form = new()
            {
                Id = item.Id,
                LeaveTypeId = item.LeaveTypeId,
                StartDate = item.StartDate,
                EndDate = item.EndDate,
                RequestComments = item.RequestComments ?? ""
            };
        }
        IsReady = true;
    }

    protected override Task<ApiResult<bool>> SaveAsync() => Api.SaveRequestAsync(form);
}
