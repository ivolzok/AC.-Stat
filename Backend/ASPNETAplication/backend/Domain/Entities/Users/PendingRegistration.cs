namespace Backend.Domain.Entities.Users;

internal class PendingRegistration
{
    internal const int LifetimeHours = 24;
    internal const int CodeLifetimeMinutes = 10;
    internal const int CodeSendIntervalSeconds = 60;

    public string Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public string? ConfirmationCodeHash { get; private set; }
    public DateTime? CodeExpiresAt { get; private set; }
    public DateTime? LastCodeSentAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    private PendingRegistration() { }

    internal PendingRegistration(string email, string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be empty");

        Email = email;

        Restart(passwordHash);
    }

    internal void Restart(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash cannot be empty");

        PasswordHash = passwordHash;
        ConfirmationCodeHash = null;
        CodeExpiresAt = null;
        ExpiresAt = DateTime.UtcNow.AddHours(LifetimeHours);
    }

    internal bool IsExpired(DateTime now)
        => now >= ExpiresAt;

    internal bool CanSendCode(DateTime now)
        => !IsExpired(now) &&
           (!LastCodeSentAt.HasValue ||
            now >= LastCodeSentAt.Value.AddSeconds(CodeSendIntervalSeconds));

    internal bool IsCodeExpired(DateTime now)
        => CodeExpiresAt.HasValue &&
           now >= CodeExpiresAt.Value;

    internal void SetConfirmationCode(string codeHash, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(codeHash))
            throw new ArgumentException("Code hash cannot be empty");

        if (!CanSendCode(now))
            throw new InvalidOperationException("Cannot send confirmation code");

        ConfirmationCodeHash = codeHash;
        LastCodeSentAt = now;
        CodeExpiresAt = now.AddMinutes(CodeLifetimeMinutes);
    }
}