using Backend.Application.Exceptions;
using NUnit.Framework;

namespace Tests.Application;

internal static class RequestAssertions
{
    internal static RequestException Throws(TestDelegate action, RequestError error, string? field = null)
    {
        return Check(Assert.Throws<RequestException>(action), error, field);
    }

    internal static RequestException ThrowsAsync(
        AsyncTestDelegate action,
        RequestError error,
        string? field = null)
    {
        return Check(Assert.ThrowsAsync<RequestException>(action), error, field);
    }

    private static RequestException Check(RequestException? exception, RequestError error, string? field)
    {
        Assert.That(exception, Is.Not.Null);
        var actual = exception!;
        Assert.That(actual.Error, Is.EqualTo(error));
        Assert.That(actual.Field, Is.EqualTo(field));
        Assert.That(string.IsNullOrWhiteSpace(actual.Message), Is.False);
        Assert.That(actual.Title is null || !string.IsNullOrWhiteSpace(actual.Title), Is.True);
        return actual;
    }
}
