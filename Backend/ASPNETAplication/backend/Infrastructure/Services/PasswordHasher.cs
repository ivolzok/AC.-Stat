using Microsoft.AspNetCore.Identity;
using Backend.Application.Interfaces.Services;

namespace Backend.Infrastructure.Services;

internal sealed class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<object> _hasher = new();
    private readonly object _user = new();

    public string Hash(string password)
    {
        return _hasher.HashPassword(_user, password);
    }

    public bool Verify(string password, string passwordHash)
    {
        try
        {
            return _hasher.VerifyHashedPassword(_user, passwordHash, password)
                is not PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
