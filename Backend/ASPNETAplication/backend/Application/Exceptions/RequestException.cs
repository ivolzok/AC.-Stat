namespace Backend.Application.Exceptions;

internal sealed class RequestException : Exception
{
    internal RequestError Error { get; }

    internal RequestException(RequestError error, string message) : base(message)
    {
        Error = error;
    }
}