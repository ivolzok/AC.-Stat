namespace Backend.Application.Interfaces.Services;

internal interface IInvitationLinkService
{
    string BuildLink(string token);

    bool TryGetToken(string? link, out string token);
}