namespace Backend.Infrastructure.Services;

internal sealed class EmailSettings
{
    public required string Host { get; init; }
    public required int Port { get; init; }
    public required string Username { get; init; }
    public required string Password { get; init; }
    public required string SenderEmail { get; init; }
    public string SenderName { get; init; } = "AC Stats";
    public bool UseSslOnConnect { get; init; } = true;
}
