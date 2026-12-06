namespace Backend.Application.Exceptions;

internal enum RequestError
{
    Validation,
    Forbidden,
    NotFound,
    Conflict,
    Gone
}