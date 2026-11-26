using System.Net;
using System.Text;
using HR.LeaveManagement.BlazorUI.Models;
using HR.LeaveManagement.BlazorUI.Services;
using HR.LeaveManagement.BlazorUI.Components.Shared;

namespace HR.LeaveManagement.Application.UnitTests;

public class ApiClientTests
{
    [Fact]
    public async Task Blazor_authentication_state_follows_login_and_logout()
    {
        var client = new LeaveApiClient(new TestFactory(new RecordingHandler()));
        using var provider = new ApiAuthenticationStateProvider(client);
        Assert.False((await provider.GetAuthenticationStateAsync()).User.Identity!.IsAuthenticated);
        var changes = 0;
        provider.AuthenticationStateChanged += _ => changes++;

        await client.LoginAsync(new LoginModel());
        var authenticated = (await provider.GetAuthenticationStateAsync()).User;
        Assert.True(authenticated.Identity!.IsAuthenticated);
        Assert.True(authenticated.IsInRole("Employee"));
        Assert.False(authenticated.IsInRole("Administrator"));
        client.Logout();
        Assert.False((await provider.GetAuthenticationStateAsync()).User.Identity!.IsAuthenticated);
        Assert.True(changes >= 2);
    }

    [Fact]
    public async Task Tokens_are_scoped_to_each_client_and_removed_on_logout()
    {
        var handler = new RecordingHandler();
        var factory = new TestFactory(handler);
        var first = new LeaveApiClient(factory);
        var second = new LeaveApiClient(factory);
        await first.LoginAsync(new LoginModel { Email = "user@example.test", Password = "secret" });
        await first.GetTypesAsync();
        Assert.Equal("Bearer test-token", handler.LastAuthorization);
        await second.GetTypesAsync();
        Assert.Null(handler.LastAuthorization);
        first.Logout();
        await first.GetTypesAsync();
        Assert.Null(handler.LastAuthorization);
        Assert.False(first.IsSignedIn);
    }

    [Fact]
    public async Task Expired_token_clears_user_session()
    {
        var handler = new RecordingHandler();
        var client = new LeaveApiClient(new TestFactory(handler));
        await client.LoginAsync(new LoginModel());
        handler.Reject = true;
        var result = await client.GetTypesAsync();
        Assert.False(result.IsSuccess);
        Assert.Contains("Reconnectez-vous", result.Message);
        Assert.False(client.IsSignedIn);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task Http_errors_are_displayed_without_exception_or_success_feedback(HttpStatusCode status)
    {
        var client = new LeaveApiClient(new TestFactory(new RecordingHandler { ErrorStatus = status }));
        var page = new FeedbackProbe();
        await page.SaveAsync(() => client.SaveTypeAsync(new LeaveTypeModel()));
        Assert.False(string.IsNullOrWhiteSpace(page.ValidationMessage));
        Assert.Null(page.SuccessMessage);
        Assert.False(page.Saved);
    }

    [Fact]
    public async Task Connection_failure_is_returned_as_feedback()
    {
        var client = new LeaveApiClient(new TestFactory(new RecordingHandler { NetworkFailure = true }));
        var response = await client.GetTypesAsync();
        Assert.False(response.IsSuccess);
        Assert.Contains("inaccessible", response.Message);
    }

    [Theory]
    [InlineData("{\"message\":\"Une ou plusieurs erreurs de validation.\",\"errors\":{\"Name\":[\"Nom déjà utilisé.\"]}}")]
    [InlineData("{\"title\":\"Validation failed\",\"errors\":{\"Name\":[\"Nom déjà utilisé.\"]}}")]
    public async Task Validation_is_returned_to_the_form_without_exception_or_success_feedback(string json)
    {
        var handler = new RecordingHandler { ValidationJson = json };
        var client = new LeaveApiClient(new TestFactory(handler));
        var page = new FeedbackProbe();
        await page.SaveAsync(() => client.SaveTypeAsync(new LeaveTypeModel { Name = "Annual" }));
        Assert.Contains("Nom déjà utilisé.", page.ValidationMessage);
        Assert.Null(page.SuccessMessage);
        Assert.False(page.Saved);
    }

    [Fact]
    public async Task Invalid_login_returns_errors_and_does_not_fetch_the_user_or_create_a_session()
    {
        var handler = new RecordingHandler { ValidationJson = "{\"message\":\"Validation\",\"errors\":{\"\":[\"Invalid email or password.\"]}}" };
        var client = new LeaveApiClient(new TestFactory(handler));
        var result = await client.LoginAsync(new LoginModel());
        Assert.False(result.IsSuccess);
        Assert.Equal(["Invalid email or password."], result.Errors[""]);
        Assert.False(client.IsSignedIn);
        Assert.Equal(1, handler.Calls);
    }

    private sealed class FeedbackProbe : ApiPageBase
    {
        public string? ValidationMessage => Error;
        public string? SuccessMessage => Success;
        public bool Saved { get; private set; }
        public Task SaveAsync(Func<Task<ApiResult<bool>>> action) => RunAsync(async () =>
        {
            if (!Accept(await action())) return;
            Saved = true;
        }, "Enregistré");
    }

    private sealed class TestFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false) { BaseAddress = new Uri("https://api.example.test/") };
    }
    private sealed class RecordingHandler : HttpMessageHandler
    {
        public string? LastAuthorization { get; private set; }
        public bool Reject { get; set; }
        public string? ValidationJson { get; set; }
        public HttpStatusCode? ErrorStatus { get; set; }
        public bool NetworkFailure { get; set; }
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            if (NetworkFailure) return Task.FromException<HttpResponseMessage>(new HttpRequestException("Connection refused"));
            LastAuthorization = request.Headers.Authorization?.ToString();
            var json = request.RequestUri!.AbsolutePath switch
            {
                "/api/auth/login" => "{\"token\":\"test-token\"}",
                "/api/auth/me" => "{\"userId\":\"employee\",\"userName\":\"employee\",\"roles\":[\"Employee\"]}",
                _ => "[]"
            };
            return Task.FromResult(new HttpResponseMessage(ErrorStatus ?? (Reject ? HttpStatusCode.Unauthorized : ValidationJson is not null ? HttpStatusCode.BadRequest : HttpStatusCode.OK))
            { Content = new StringContent(ValidationJson ?? json, Encoding.UTF8, "application/json") });
        }
    }
}
