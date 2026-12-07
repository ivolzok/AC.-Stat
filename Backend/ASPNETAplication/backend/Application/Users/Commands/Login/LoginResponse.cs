namespace Backend.Application.Users.Commands.Login;

internal sealed record LoginResponse(
    string Message,
    string Token
    );