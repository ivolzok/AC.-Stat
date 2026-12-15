using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Backend.Application.Interfaces.Services;

namespace Backend.Infrastructure.Services;

internal sealed class ConfirmationCodeService : IConfirmationCodeService
{
    private readonly byte[] _key;

    public ConfirmationCodeService(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (key.Length < 32)
            throw new ArgumentException("Secret key is too short.", nameof(key));

        _key = key.ToArray();
    }

    public int GenerateCode()
    {
        return RandomNumberGenerator.GetInt32(1000000, 10000000);
    }

    public string Hash(string email, int code)
    {
        return Convert.ToBase64String(ComputeHash(email, code));
    }

    public bool Verify(string email, int code, string codeHash)
    {
        Span<byte> expected = stackalloc byte[32];

        if (!Convert.TryFromBase64String(codeHash, expected, out var bytesWritten) ||
            bytesWritten is not 32)
            return false;

        return CryptographicOperations.FixedTimeEquals(
            ComputeHash(email, code),
            expected
        );
    }

    private byte[] ComputeHash(string email, int code)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var normalizedCode = code.ToString(CultureInfo.InvariantCulture);
        var message = $"{normalizedEmail}:{normalizedCode}";

        return HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(message));
    }
}
