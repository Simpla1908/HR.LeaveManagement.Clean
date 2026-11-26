using HR.LeaveManagement.Api.Validation;
using Microsoft.AspNetCore.Mvc;

namespace HR.LeaveManagement.Api;

public static class ApiServiceRegistration
{
    public static IApplicationBuilder UseApiStatusCodePages(this IApplicationBuilder app) =>
        app.UseStatusCodePages(async context =>
        {
            var response = context.HttpContext.Response;
            var message = response.StatusCode switch
            {
                StatusCodes.Status401Unauthorized => "Authentification requise. Reconnectez-vous.",
                StatusCodes.Status403Forbidden => "Vous n'avez pas accès à cette opération.",
                StatusCodes.Status404NotFound => "La ressource demandée est introuvable.",
                StatusCodes.Status405MethodNotAllowed => "Cette méthode HTTP n'est pas autorisée.",
                _ => "Le serveur n'a pas pu traiter la demande. Réessayez plus tard."
            };
            await response.WriteAsJsonAsync(new ApiErrorResponse(message, new Dictionary<string, string[]>()),
                context.HttpContext.RequestAborted);
        });

    public static IMvcBuilder AddApiControllers(this IServiceCollection services) =>
        services.AddControllers().ConfigureApiBehaviorOptions(options =>
        {
            // Binding errors and DataAnnotations use the same contract as application validation.
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState.Where(x => x.Value?.Errors.Count > 0)
                    .ToDictionary(x => x.Key, x => x.Value!.Errors.Select(error =>
                        string.IsNullOrWhiteSpace(error.ErrorMessage)
                            ? "La valeur fournie est invalide."
                            : error.ErrorMessage).Distinct().ToArray());
                return new BadRequestObjectResult(new ValidationErrorResponse(errors));
            };
        });
}
