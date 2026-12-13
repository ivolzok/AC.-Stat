using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Moq;
using Tests.TestSupport;
using Backend.Api.Errors;
using Backend.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using NUnit.Framework;

namespace Tests.Api.Errors;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ExceptionHandlerTests
{
    [TestCase(17, "17")]
    [TestCase(-1, "0")]
    [TestCase(null, null)]
    public async Task WritesErrorJsonAndRetryHeader(int? retry, string? expected)
    {
        using var provider = new ServiceCollection().AddLogging().BuildServiceProvider();
        using var stream = new MemoryStream();
        var context = new DefaultHttpContext
        {
            RequestServices = provider
        };
        context.Response.Body = stream;
        context.Features.Set<IExceptionHandlerFeature>(
            new ExceptionHandlerFeature
            {
                Error = new RequestException(RequestError.TooManyRequests, "wait", retryAfterSeconds: retry)
            });

        await ExceptionHandler.HandleAsync(context).ConfigureAwait(false);

        Assert.That(context.Response.StatusCode, Is.EqualTo(429));
        Assert.That(
            context.Response.Headers.TryGetValue("Retry-After", out var header),
            Is.EqualTo(retry.HasValue));
        if (retry.HasValue)
            Assert.That(header.ToString(), Is.EqualTo(expected));
        using var json = JsonDocument.Parse(stream.ToArray());
        Assert.That(json.RootElement.GetProperty("status").GetInt32(), Is.EqualTo(429));
        Assert.That(json.RootElement.GetProperty("errors").GetProperty("$")[0].GetString(), Is.EqualTo("wait"));
    }

    [TestCase(500)]
    [TestCase(503)]
    public async Task HandlesKnownAndUnknownErrors(int status)
    {
        using var provider = new ServiceCollection().AddLogging().BuildServiceProvider();
        using var stream = new MemoryStream();
        var context = new DefaultHttpContext
        {
            RequestServices = provider
        };
        context.Response.Body = stream;
        Exception exception = status switch
        {
            503 => new RequestException(RequestError.ServiceUnavailable, "unavailable"),
            413 => new BadHttpRequestException("secret", 413),
            _ => new InvalidOperationException("secret")
        };
        context.Features.Set<IExceptionHandlerFeature>(new ExceptionHandlerFeature
        {
            Error = exception
        });

        await ExceptionHandler.HandleAsync(context).ConfigureAwait(false);

        Assert.That(context.Response.StatusCode, Is.EqualTo(status));
        Assert.That(context.Response.Headers.ContainsKey("Retry-After"), Is.False);
        using var json = JsonDocument.Parse(stream.ToArray());
        Assert.That(json.RootElement.GetProperty("status").GetInt32(), Is.EqualTo(status));
        Assert.That(json.RootElement.GetRawText(), Does.Not.Contain("secret"));
    }

    [Test]
    public async Task DoesNotWriteAfterRequestCancellation()
    {
        using var stream = new MemoryStream();
        var context = new DefaultHttpContext
        {
            RequestAborted = new CancellationToken(true)
        };
        context.Response.Body = stream;

        await ExceptionHandler.HandleAsync(context).ConfigureAwait(false);

        Assert.That(stream.Length, Is.Zero);
        Assert.That(context.Response.StatusCode, Is.EqualTo(200));
    }

    [TestCase(400, null)]
    [TestCase(500, LogLevel.Error)]
    [TestCase(503, LogLevel.Warning)]
    public async Task LogsOnlyServerErrorsWithRouteAndStatus(int status, LogLevel? level)
    {
        var logger = new RecordingLogger<ExceptionHandlerTests>();
        var factory = new Mock<ILoggerFactory>(MockBehavior.Strict);

        factory.Setup(x => x.CreateLogger(typeof(ExceptionHandler).FullName!)).Returns(logger);

        using var provider = new ServiceCollection().AddSingleton(factory.Object).BuildServiceProvider();
        using var stream = new MemoryStream();
        var context = CreateLoggedErrorContext(provider, stream, status);

        await ExceptionHandler.HandleAsync(context).ConfigureAwait(false);

        Assert.That(context.Response.StatusCode, Is.EqualTo(status));
        if (level is null)
        {
            Assert.That(logger.Entries, Is.Empty);

            factory.VerifyNoOtherCalls();
            return;
        }
        var entry = logger.Entries.Single();
        Assert.That(entry.Level, Is.EqualTo(level.Value));
        Assert.That(entry.Properties["StatusCode"], Is.EqualTo(status));
        Assert.That(entry.Properties["Route"], Is.EqualTo("/api/test"));
        Assert.That(entry.Properties["Method"], Is.EqualTo("POST"));
        Assert.That(entry.Message, Does.StartWith($"HTTP {status}. Method: POST; Route: /api/test"));
        if (status == 500)
            Assert.That(entry.Properties["ExceptionType"], Is.EqualTo(typeof(BadHttpRequestException).FullName));

        factory.Verify(x => x.CreateLogger(typeof(ExceptionHandler).FullName!), Times.Once);
        factory.VerifyNoOtherCalls();
    }

    private static DefaultHttpContext CreateLoggedErrorContext(IServiceProvider provider, Stream stream, int status)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = provider
        };
        context.Request.Method = "POST";
        context.Response.Body = stream;
        var feature = new ExceptionHandlerFeature
        {
            Error = new BadHttpRequestException("secret", status),
            Endpoint = new RouteEndpoint(
                _ => Task.CompletedTask,
                RoutePatternFactory.Parse("/api/test"),
                0,
                EndpointMetadataCollection.Empty,
                "test")
        };
        context.Features.Set<IExceptionHandlerFeature>(feature);

        return context;
    }
}
