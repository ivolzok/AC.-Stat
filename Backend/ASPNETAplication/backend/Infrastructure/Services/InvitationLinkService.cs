using Backend.Application.Interfaces.Services;

namespace Backend.Infrastructure.Services;

internal sealed class InvitationLinkService : IInvitationLinkService
{
    private readonly string _prefix;

    public InvitationLinkService(string address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) ||
            !uri.IsWellFormedOriginalString() ||
            uri.Scheme is not ("http" or "https") ||
            uri.Host.Length is 0 ||
            uri.UserInfo.Length is not 0 ||
            uri.Query.Length is not 0 ||
            uri.Fragment.Length is not 0)
            throw new ArgumentException("Invalid Frontend address.", nameof(address));

        _prefix = $"{address.TrimEnd('/')}/groups/join?invitation=";
    }

    public string BuildLink(string token)
    {
        if (!IsValidToken(token))
            throw new ArgumentException("Invalid invitation token.", nameof(token));

        return _prefix + token;
    }

    public bool TryGetToken(string? link, out string token)
    {
        token = string.Empty;

        if (link is null || !link.StartsWith(_prefix, StringComparison.Ordinal))
            return false;

        var value = link[_prefix.Length..];

        if (!IsValidToken(value))
            return false;

        token = value;

        return true;
    }

    private static bool IsValidToken(string? token)
    {
        return token is { Length: 64 } &&
               token.All(static c =>
                   c is >= '0' and <= '9' or >= 'a' and <= 'f');
    }
}
