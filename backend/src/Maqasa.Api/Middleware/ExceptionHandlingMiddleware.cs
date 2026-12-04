using System.Net;
using System.Text.Json;
using FluentValidation;
using Maqasa.Domain.Exceptions;

namespace Maqasa.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Unhandled exception");
            await WriteProblemAsync(context, exception);
        }
    }

    private static async Task WriteProblemAsync(HttpContext context, Exception exception)
    {
        var (status, title) = exception switch
        {
            ValidationException => (HttpStatusCode.BadRequest, "Validation failed"),
            NotFoundException => (HttpStatusCode.NotFound, "Resource not found"),
            DomainException => (HttpStatusCode.UnprocessableEntity, "Domain rule violated"),
            _ => (HttpStatusCode.InternalServerError, "Unexpected error")
        };

        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/json";

        object body = exception is ValidationException validation
            ? new
            {
                title,
                status = (int)status,
                errors = validation.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray())
            }
            : new { title, status = (int)status, detail = exception.Message };

        await context.Response.WriteAsync(JsonSerializer.Serialize(body, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }
}
