namespace Backend.Application.Interfaces.Services;

internal interface IEmailService
{
    Task SendConfirmationCodeAsync(
        string email,
        int code,
        CancellationToken ct);
}