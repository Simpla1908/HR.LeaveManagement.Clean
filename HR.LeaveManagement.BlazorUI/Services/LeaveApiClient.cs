using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Contracts;

namespace HR.LeaveManagement.BlazorUI.Services;

// Une instance par circuit Blazor : le jeton n'est jamais partagé entre utilisateurs.
public sealed class LeaveApiClient(IHttpClientFactory factory) : ILeaveApiClient
{
    private string? token;
    public CurrentUser? User { get; private set; }
    public bool IsSignedIn => User is not null;
    public event Action? SessionChanged;

    public async Task<ApiResult<bool>> LoginAsync(LoginModel model)
    {
        Logout();
        var response = await SendAsync<LoginResponse>(HttpMethod.Post, "api/auth/login", model);
        if (!response.IsSuccess) return ApiResult<bool>.Invalid(response.Message!, response.Errors);
        token = response.Value!.Token;
        try
        {
            var currentUser = await SendAsync<CurrentUser>(HttpMethod.Get, "api/auth/me");
            if (!currentUser.IsSuccess)
            {
                Logout();
                return ApiResult<bool>.Invalid(currentUser.Message!, currentUser.Errors);
            }
            User = currentUser.Value;
            SessionChanged?.Invoke();
            return ApiResult<bool>.Success(true);
        }
        catch (HttpRequestException)
        {
            Logout();
            return ApiResult<bool>.Invalid("Le serveur est inaccessible. Réessayez plus tard.", new Dictionary<string, string[]>());
        }
    }
    public void Logout()
    {
        token = null;
        User = null;
        SessionChanged?.Invoke();
    }
    public Task<ApiResult<bool>> RegisterAsync(RegistrationModel model) => SendAsync(HttpMethod.Post, "api/auth/register", model);
    public Task<ApiResult<List<UserModel>>> GetUsersAsync() => SendAsync<List<UserModel>>(HttpMethod.Get, "api/users");
    public Task<ApiResult<bool>> SaveUserAsync(UserFormModel model)
    {
        if (model.Id.Length == 0)
            return SendAsync(HttpMethod.Post, "api/users", new { model.FirstName, model.LastName, model.UserName, model.Email, model.Role, model.Password });
        return SendAsync(HttpMethod.Put, $"api/users/{Uri.EscapeDataString(model.Id)}",
            new { model.FirstName, model.LastName, model.UserName, model.Email, model.Role });
    }
    public Task<ApiResult<bool>> DeleteUserAsync(string id) => SendAsync(HttpMethod.Delete, $"api/users/{Uri.EscapeDataString(id)}");
    public Task<ApiResult<List<LeaveTypeModel>>> GetTypesAsync() => SendAsync<List<LeaveTypeModel>>(HttpMethod.Get, "api/LeaveTypes");
    public Task<ApiResult<LeaveTypeModel>> GetTypeAsync(int id) => SendAsync<LeaveTypeModel>(HttpMethod.Get, $"api/LeaveTypes/{id}");
    public Task<ApiResult<bool>> CreateTypeAsync(LeaveTypeModel model) => SendAsync(HttpMethod.Post, "api/LeaveTypes", model);
    public Task<ApiResult<bool>> SaveTypeAsync(LeaveTypeModel model) => SendAsync(model.Id == 0 ? HttpMethod.Post : HttpMethod.Put,
        model.Id == 0 ? "api/LeaveTypes" : $"api/LeaveTypes/{model.Id}", model);
    public Task<ApiResult<bool>> DeleteTypeAsync(int id) => SendAsync(HttpMethod.Delete, $"api/LeaveTypes/{id}");
    public Task<ApiResult<List<AllocationModel>>> GetAllocationsAsync() => SendAsync<List<AllocationModel>>(HttpMethod.Get,
        User?.IsAdministrator == true ? "api/LeaveAllocations" : "api/LeaveAllocations/mine");
    public Task<ApiResult<bool>> AllocateAsync(int typeId) => SendAsync(HttpMethod.Post, "api/LeaveAllocations", new { leaveTypeId = typeId });
    public Task<ApiResult<AllocationModel>> GetAllocationAsync(int id) => SendAsync<AllocationModel>(HttpMethod.Get, $"api/LeaveAllocations/{id}");
    public Task<ApiResult<bool>> SaveAllocationAsync(AllocationFormModel model) => SendAsync(HttpMethod.Put, $"api/LeaveAllocations/{model.Id}", model);
    public Task<ApiResult<bool>> DeleteAllocationAsync(int id) => SendAsync(HttpMethod.Delete, $"api/LeaveAllocations/{id}");
    public Task<ApiResult<List<LeaveRequestModel>>> GetRequestsAsync() => SendAsync<List<LeaveRequestModel>>(HttpMethod.Get, "api/LeaveRequests");
    public Task<ApiResult<bool>> SaveRequestAsync(RequestFormModel model) => SendAsync(model.Id == 0 ? HttpMethod.Post : HttpMethod.Put,
        model.Id == 0 ? "api/LeaveRequests" : $"api/LeaveRequests/{model.Id}", model);
    public Task<ApiResult<LeaveRequestModel>> GetRequestAsync(int id) => SendAsync<LeaveRequestModel>(HttpMethod.Get, $"api/LeaveRequests/{id}");
    public Task<ApiResult<bool>> CancelAsync(int id) => SendAsync(HttpMethod.Put, $"api/LeaveRequests/{id}/cancel");
    public Task<ApiResult<bool>> DeleteRequestAsync(int id) => SendAsync(HttpMethod.Delete, $"api/LeaveRequests/{id}");
    public Task<ApiResult<bool>> ApproveAsync(int id, bool approved) => SendAsync(HttpMethod.Put, $"api/LeaveRequests/{id}/approval", new { id, approved });

    private async Task<ApiResult<bool>> SendAsync(HttpMethod method, string path, object? body = null)
    {
        using var response = await SendCoreAsync(method, path, body);
        return response.IsSuccessStatusCode
            ? ApiResult<bool>.Success(true)
            : await ReadValidationAsync<bool>(response);
    }
    private async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string path, object? body = null)
    {
        using var response = await SendCoreAsync(method, path, body);
        if (!response.IsSuccessStatusCode) return await ReadValidationAsync<T>(response);
        try
        {
            var value = await response.Content.ReadFromJsonAsync<T>();
            return value is null
                ? ApiResult<T>.Invalid("La réponse de l'API est vide.", new Dictionary<string, string[]>())
                : ApiResult<T>.Success(value);
        }
        catch (JsonException)
        {
            return ApiResult<T>.Invalid("La réponse du serveur est invalide. Réessayez plus tard.", new Dictionary<string, string[]>());
        }
    }
    private async Task<HttpResponseMessage> SendCoreAsync(HttpMethod method, string path, object? body)
    {
        using var client = factory.CreateClient("LeaveApi");
        using var request = new HttpRequestMessage(method, path);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        try
        {
            var response = await client.SendAsync(request);
            if (response.StatusCode == HttpStatusCode.Unauthorized) Logout();
            return response;
        }
        catch (HttpRequestException)
        {
            return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
            {
                Content = JsonContent.Create(new { message = "Le serveur est inaccessible. Réessayez plus tard." })
            };
        }
        catch (TaskCanceledException)
        {
            return new HttpResponseMessage(HttpStatusCode.GatewayTimeout)
            {
                Content = JsonContent.Create(new { message = "Le serveur met trop de temps à répondre. Réessayez." })
            };
        }
    }

    private static async Task<ApiResult<T>> ReadValidationAsync<T>(HttpResponseMessage response)
    {
        var message = response.StatusCode switch
        {
            HttpStatusCode.BadRequest => "Une ou plusieurs erreurs de validation.",
            HttpStatusCode.Unauthorized => "Votre session a expiré ou vos droits ont changé. Reconnectez-vous.",
            HttpStatusCode.Forbidden => "Vous n'avez pas accès à cette opération.",
            HttpStatusCode.NotFound => "La ressource demandée est introuvable.",
            _ => "Le serveur n'a pas pu traiter la demande. Réessayez plus tard."
        };
        var errors = new Dictionary<string, string[]>();
        try
        {
            using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (problem.RootElement.ValueKind != JsonValueKind.Object) return ApiResult<T>.Invalid(message, errors);
            if ((problem.RootElement.TryGetProperty("message", out var text)
                || problem.RootElement.TryGetProperty("title", out text)) && text.ValueKind == JsonValueKind.String)
                message = text.GetString() ?? message;
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                message = "Votre session a expiré ou vos droits ont changé. Reconnectez-vous.";
            if (problem.RootElement.TryGetProperty("errors", out var fields)
                && fields.ValueKind == JsonValueKind.Object)
                errors = fields.EnumerateObject().Where(field => field.Value.ValueKind == JsonValueKind.Array)
                    .ToDictionary(field => field.Name, field => field.Value.EnumerateArray()
                        .Where(value => value.ValueKind == JsonValueKind.String).Select(value => value.GetString()!).ToArray());
        }
        catch (JsonException) { }
        return ApiResult<T>.Invalid(message, errors);
    }
}
