using System.Globalization;
using Backend.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace Backend.Api.Errors;

internal static class ExceptionHandler
{
    internal static async Task HandleAsync(HttpContext context)
    {
        var feature = context.Features.Get<IExceptionHandlerFeature>();
        var exception = feature?.Error;

        if (context.RequestAborted.IsCancellationRequested)
            return;

        var error = exception switch
        {
            RequestException requestException => ApiErrorFactory.FromException(requestException),
            BadHttpRequestException badRequestException => ApiErrorFactory.FromStatusCode(badRequestException.StatusCode),
            _ => ApiErrorFactory.FromStatusCode(StatusCodes.Status500InternalServerError)
        };
        
        if (error.Status >= StatusCodes.Status500InternalServerError)
        {
            var logger = context.RequestServices.GetRequiredService<ILoggerFactory>()
                .CreateLogger(typeof(ExceptionHandler).FullName!);
            var route = (feature?.Endpoint as RouteEndpoint)?.RoutePattern.RawText ?? "<unknown>";

            if (error.Status == StatusCodes.Status503ServiceUnavailable)
            {
                logger.LogWarning("HTTP {StatusCode}. Method: {Method}; Route: {Route}",
                    error.Status, context.Request.Method, route);
            }
            else
            {
                logger.LogError(
                    "HTTP {StatusCode}. Method: {Method}; Route: {Route}; Exception: {ExceptionType}; Cause: {CauseType}; SQLSTATE: {SqlState}; Stack: {StackTrace}",
                    error.Status, context.Request.Method, route, exception?.GetType().FullName,
                    exception?.GetBaseException().GetType().FullName,
                    (exception?.GetBaseException() as System.Data.Common.DbException)?.SqlState,
                    exception?.StackTrace);
            }
        }

        context.Response.StatusCode = error.Status;

        if (error.Status == StatusCodes.Status429TooManyRequests &&
            exception is RequestException { RetryAfterSeconds: int seconds })
        {
            context.Response.Headers["Retry-After"] = Math.Max(0, seconds).ToString(CultureInfo.InvariantCulture);
        }

        await context.Response.WriteAsJsonAsync(error, context.RequestAborted);
    }
}