using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext httpContext)
    {
        try
        {
            await _next(httpContext);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Wystąpił błąd: {ex.Message}");
            await HandleExceptionAsync(httpContext, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var response = new
        {
            StatusCode = context.Response.StatusCode,
            Message = exception switch
            {
                KeyNotFoundException => "Resource not found",
                UnauthorizedAccessException => "Unauthorized",
                ValidationException => "Validation failed",
                _ => "Internal server error"
            },
            Details = exception.Message
        };

        if (exception is KeyNotFoundException)
            context.Response.StatusCode = (int)HttpStatusCode.NotFound;
        else if (exception is UnauthorizedAccessException)
            context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;
        else if (exception is ValidationException)
            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;
        else
            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

        return context.Response.WriteAsync(JsonSerializer.Serialize(response));
    }

}
