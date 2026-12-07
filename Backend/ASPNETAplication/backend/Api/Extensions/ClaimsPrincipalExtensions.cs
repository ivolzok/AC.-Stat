using System.Security.Claims;
using Backend.Application.Exceptions;

namespace Backend.Api.Extensions;

internal static class ClaimsPrincipalExtensions
{
    internal static int GetCurrentUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirst("sub")?.Value;

        if (!int.TryParse(value, out var userId) || userId <= 0)
            throw new RequestException(RequestError.Unauthorized, "Требуется авторизация");

        return userId;
    }
}