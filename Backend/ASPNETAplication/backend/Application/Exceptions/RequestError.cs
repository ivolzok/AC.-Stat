namespace Backend.Application.Exceptions;

internal enum RequestError
{
    Unauthorized,
    Validation,
    Forbidden,
    NotFound,
    Conflict,
    Gone,
    TooManyRequests,
    ServiceUnavailable
}