namespace Backend.Application.Exceptions;

internal sealed class RequestException : Exception
{
    internal RequestError Error { get; }
    internal string? Field { get; }
    internal string? Title { get; }
    internal int? RetryAfterSeconds { get; }

    internal RequestException(
        RequestError error,
        string message,
        string? field = null,
        string? title = null,
        int? retryAfterSeconds = null)
        : base(message)
    {
        Error = error;
        Field = field;
        Title = title;
        RetryAfterSeconds = retryAfterSeconds;
    }
}