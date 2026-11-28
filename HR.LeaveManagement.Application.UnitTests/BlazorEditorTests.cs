using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using HR.LeaveManagement.BlazorUI.Components.Pages;
using HR.LeaveManagement.BlazorUI.Components.Pages.Administration;
using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Authorization;

namespace HR.LeaveManagement.Application.UnitTests;

public class BlazorEditorTests
{
    [Theory]
    [InlineData(typeof(LeaveTypeEditor), "/types-conge/nouveau", "/types-conge/{Id:int}/modifier", "Administrator")]
    [InlineData(typeof(AllocationEditor), "/allocations/nouvelle", "/allocations/{Id:int}/modifier", "Administrator")]
    [InlineData(typeof(RequestEditor), "/demandes/nouvelle", "/demandes/{Id:int}/modifier", null)]
    public void Editor_routes_keep_the_required_authorization(Type component, string create, string edit, string? role)
    {
        var routes = component.GetCustomAttributes(typeof(RouteAttribute), true).Cast<RouteAttribute>()
            .Select(attribute => attribute.Template).ToList();
        Assert.Contains(create, routes);
        Assert.Contains(edit, routes);
        var authorization = Assert.Single(component.GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>());
        Assert.Equal(role, authorization.Roles);
    }

    [Fact]
    public async Task Type_editor_loads_the_route_id_and_returns_to_list_after_update()
    {
        var handler = new ApiHandler();
        var api = await SignIn(handler);
        var navigation = new TestNavigation();
        var page = new TypeEditorProbe(api, navigation);

        await page.Open(7);
        Assert.True(page.Ready);
        Assert.Contains("/api/LeaveTypes/7", handler.Paths);
        await page.Submit();

        Assert.Equal(HttpMethod.Put, handler.SavedMethod);
        Assert.Equal("/api/LeaveTypes/7", handler.SavedPath);
        Assert.Equal("Congé annuel", handler.SavedBody.GetProperty("name").GetString());
        Assert.EndsWith("/types-conge?saved=true", navigation.Uri);
    }

    [Fact]
    public async Task Navigating_from_edit_to_create_resets_the_form_and_uses_post()
    {
        var handler = new ApiHandler();
        var page = new TypeEditorProbe(await SignIn(handler), new TestNavigation());

        await page.Open(7);
        await page.Open(null);
        await page.Submit();

        Assert.Equal(HttpMethod.Post, handler.SavedMethod);
        Assert.Equal("/api/LeaveTypes", handler.SavedPath);
        Assert.Equal(0, handler.SavedBody.GetProperty("id").GetInt32());
        Assert.Equal("", handler.SavedBody.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Missing_type_keeps_the_editor_hidden_and_displays_the_error()
    {
        var handler = new ApiHandler { MissingType = true };
        var page = new TypeEditorProbe(await SignIn(handler), new TestNavigation());

        await page.Open(7);

        Assert.False(page.Ready);
        Assert.Contains("introuvable", page.Message);
    }

    [Fact]
    public async Task Failed_save_keeps_the_form_and_does_not_navigate()
    {
        var handler = new ApiHandler { RejectSave = true };
        var navigation = new TestNavigation();
        var page = new TypeEditorProbe(await SignIn(handler), navigation);
        await page.Open(7);

        await page.Submit();

        Assert.True(page.Ready);
        Assert.Contains("Nom déjà utilisé", page.Message);
        Assert.Equal("https://ui.test/", navigation.Uri);
    }

    [Fact]
    public async Task Allocation_edit_preserves_employee_type_and_period()
    {
        var handler = new ApiHandler();
        var page = new AllocationEditorProbe(await SignIn(handler), new TestNavigation());

        await page.Open(9);
        Assert.True(page.Ready);
        await page.Submit();

        Assert.Equal("/api/LeaveAllocations/9", handler.SavedPath);
        Assert.Equal(7, handler.SavedBody.GetProperty("leaveTypeId").GetInt32());
        Assert.Equal(DateTime.UtcNow.Year, handler.SavedBody.GetProperty("period").GetInt32());
        Assert.Equal(12, handler.SavedBody.GetProperty("numberOfDays").GetInt32());
    }

    [Fact]
    public async Task Approved_request_cannot_be_opened_for_editing()
    {
        var handler = new ApiHandler();
        var page = new RequestEditorProbe(await SignIn(handler), new TestNavigation());

        await page.Open(3);

        Assert.False(page.Ready);
        Assert.Contains("en attente", page.Message);
    }

    private static async Task<LeaveApiClient> SignIn(ApiHandler handler)
    {
        var api = new LeaveApiClient(new TestFactory(handler));
        Assert.True((await api.LoginAsync(new LoginModel())).IsSuccess);
        return api;
    }

    private sealed class TypeEditorProbe : LeaveTypeEditor
    {
        public TypeEditorProbe(LeaveApiClient api, NavigationManager navigation)
        {
            Api = api;
            Navigation = navigation;
        }
        public bool Ready => IsReady;
        public string? Message => Error;
        public Task Open(int? id) { Id = id; return OnParametersSetAsync(); }
        public Task Submit() => Save();
    }

    private sealed class AllocationEditorProbe : AllocationEditor
    {
        public AllocationEditorProbe(LeaveApiClient api, NavigationManager navigation)
        {
            Api = api;
            Navigation = navigation;
        }
        public bool Ready => IsReady;
        public Task Open(int id) { Id = id; return OnParametersSetAsync(); }
        public Task Submit() => Save();
    }

    private sealed class RequestEditorProbe : RequestEditor
    {
        public RequestEditorProbe(LeaveApiClient api, NavigationManager navigation)
        {
            Api = api;
            Navigation = navigation;
        }
        public bool Ready => IsReady;
        public string? Message => Error;
        public Task Open(int id) { Id = id; return OnParametersSetAsync(); }
    }

    private sealed class TestNavigation : NavigationManager
    {
        public TestNavigation() => Initialize("https://ui.test/", "https://ui.test/");
        protected override void NavigateToCore(string uri, bool forceLoad) => Uri = ToAbsoluteUri(uri).ToString();
        protected override void NavigateToCore(string uri, NavigationOptions options) => Uri = ToAbsoluteUri(uri).ToString();
    }

    private sealed class TestFactory(ApiHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false)
        {
            BaseAddress = new Uri("https://api.test/")
        };
    }

    private sealed class ApiHandler : HttpMessageHandler
    {
        public bool MissingType { get; init; }
        public bool RejectSave { get; init; }
        public List<string> Paths { get; } = [];
        public HttpMethod? SavedMethod { get; private set; }
        public string? SavedPath { get; private set; }
        public JsonElement SavedBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            Paths.Add(path);
            if (request.Method != HttpMethod.Get && path != "/api/auth/login")
            {
                SavedMethod = request.Method;
                SavedPath = path;
                SavedBody = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
                return RejectSave
                    ? Reply(new { message = "Nom déjà utilisé" }, HttpStatusCode.BadRequest)
                    : new HttpResponseMessage(HttpStatusCode.NoContent);
            }
            return path switch
            {
                "/api/auth/login" => Reply(new { token = "test" }),
                "/api/auth/me" => Reply(new { userId = "employee", userName = "admin", roles = new[] { "Administrator" } }),
                "/api/LeaveTypes" => Reply(new[] { new { id = 7, name = "Congé annuel", defaultDays = 20 } }),
                "/api/LeaveTypes/7" when MissingType => Reply(new { message = "Type introuvable" }, HttpStatusCode.NotFound),
                "/api/LeaveTypes/7" => Reply(new { id = 7, name = "Congé annuel", defaultDays = 20 }),
                "/api/LeaveAllocations/9" => Reply(new { id = 9, employeeId = "employee", leaveTypeId = 7, period = DateTime.UtcNow.Year, numberOfDays = 12, leaveType = new { name = "Congé annuel" } }),
                "/api/users" => Reply(new[] { new { id = "employee", firstName = "Amina", lastName = "Test" } }),
                "/api/LeaveRequests/3" => Reply(new { id = 3, approved = true }),
                _ => Reply(new { message = "Route inconnue" }, HttpStatusCode.NotFound)
            };
        }

        private static HttpResponseMessage Reply(object value, HttpStatusCode status = HttpStatusCode.OK)
            => new(status) { Content = JsonContent.Create(value) };
    }
}
