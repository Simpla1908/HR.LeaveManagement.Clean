using System.Text.Json;
using HR.LeaveManagement.Api.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace HR.LeaveManagement.Persistence.IntegrationTests;

public class GlobalExceptionHandlerTests
{
    [Fact]
    public async Task Unexpected_errors_return_a_safe_500_without_exposing_technical_details()
    {
        using var services = new ServiceCollection().AddOptions().BuildServiceProvider();
        using var body = new MemoryStream();
        var context = new DefaultHttpContext { RequestServices = services, TraceIdentifier = "test-request-id" };
        context.Response.Body = body;
        var handler = new GlobalExceptionHandler(NullLogger<GlobalExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(context,
            new InvalidOperationException("Technical error"), TestContext.Current.CancellationToken);

        Assert.True(handled);
        Assert.Equal(500, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        body.Position = 0;
        using var json = await JsonDocument.ParseAsync(body, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Equal("Une erreur interne est survenue. Réessayez plus tard.", json.RootElement.GetProperty("message").GetString());
        Assert.Equal(500, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("test-request-id", json.RootElement.GetProperty("traceId").GetString());
        Assert.DoesNotContain("Technical error", json.RootElement.GetRawText());
    }
}
