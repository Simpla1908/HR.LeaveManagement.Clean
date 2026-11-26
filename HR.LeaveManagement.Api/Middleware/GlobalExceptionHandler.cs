
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore.Internal;

namespace HR.LeaveManagement.Api.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        // Les erreurs attendues passent par Result<T>. Ici, seules les exceptions techniques arrivent.
        _logger.LogError(exception, "Unhandled application exception");
        const int statusCode = StatusCodes.Status500InternalServerError;
        const string message = "Une erreur interne est survenue. Réessayez plus tard.";

        // Garder les détails techniques dans les logs et fournir une référence au client.
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = message,
            Type = $"https://httpstatuses.com/{statusCode}"
        };
        problem.Extensions["message"] = message;
        problem.Extensions["traceId"] = httpContext.TraceIdentifier;

        httpContext.Response.StatusCode = statusCode;

        await httpContext.Response.WriteAsJsonAsync(
            problem,
            options: null,
            contentType: "application/problem+json",
            cancellationToken: cancellationToken);

        return true;
    }


  
}


