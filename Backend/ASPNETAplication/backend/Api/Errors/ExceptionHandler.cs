using System.Globalization;
using Backend.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;

namespace Backend.Api.Errors;

internal static class ExceptionHandler
{
    internal static async Task HandleAsync(HttpContext context)
    {
        var exception = context.Features.Get<IExceptionHandlerFeature>()?.Error;

        if (context.RequestAborted.IsCancellationRequested)
            return;

        var error = exception switch
        {
            RequestException requestException => ApiErrorFactory.FromException(requestException),
            BadHttpRequestException badRequestException => ApiErrorFactory.FromStatusCode(badRequestException.StatusCode),
            _ => ApiErrorFactory.FromStatusCode(StatusCodes.Status500InternalServerError)
        };
        
        context.Response.StatusCode = error.Status;

        if (error.Status == StatusCodes.Status429TooManyRequests &&
            exception is RequestException { RetryAfterSeconds: int seconds })
        {
            context.Response.Headers["Retry-After"] = Math.Max(0, seconds).ToString(CultureInfo.InvariantCulture);
        }

        await context.Response.WriteAsJsonAsync(error, context.RequestAborted);
    }
}
