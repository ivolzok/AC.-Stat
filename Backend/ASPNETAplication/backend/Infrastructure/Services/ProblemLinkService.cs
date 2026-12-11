using System.Globalization;
using Backend.Application.Interfaces.Services;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.WebUtilities;

namespace Backend.Infrastructure.Services;

internal sealed class ProblemLinkService : IProblemLinkService
{
    public bool TryParse(string? link, out PlatformType platform, out int platformProblemId)
    {
        platform = default;
        platformProblemId = 0;

        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri))
            return false;

        if (!uri.IsWellFormedOriginalString())
            return false;

        if (uri.Scheme is not ("http" or "https"))
            return false;

        if (!uri.IsDefaultPort ||
            uri.UserInfo.Length is not 0 ||
            uri.Fragment.Length is not 0)
            return false;

        switch (uri.Host)
        {
            case "acm.timus.ru":
                if (!TryParseTimus(uri, out platformProblemId))
                    return false;

                platform = PlatformType.Timus;
                return true;

            case "acmp.ru":
                if (!TryParseAcmp(uri, out platformProblemId))
                    return false;

                platform = PlatformType.Acmp;
                return true;

            default:
                return false;
        }
    }

    private static bool TryParseTimus(Uri uri, out int id)
    {
        id = 0;

        if (!string.Equals(uri.AbsolutePath, "/problem.aspx", StringComparison.Ordinal))
            return false;

        var query = QueryHelpers.ParseQuery(uri.Query);

        if (query.Any(static p =>
                p.Value.Count is not 1 ||
                p.Key is not ("num" or "space" or "locale")))
            return false;

        if (query.TryGetValue("space", out var space) &&
            !string.Equals(space.ToString(), "1", StringComparison.Ordinal))
            return false;

        if (query.TryGetValue("locale", out var locale) &&
            locale.ToString() is not ("ru" or "en"))
            return false;

        if (!query.TryGetValue("num", out var num))
            return false;

        return TryParseId(num.ToString(), out id);
    }

    private static bool TryParseAcmp(Uri uri, out int id)
    {
        id = 0;

        if (uri.AbsolutePath is not ("/index.asp" or "/"))
            return false;

        var query = QueryHelpers.ParseQuery(uri.Query);

        if (query.Any(static p =>
                p.Value.Count is not 1 ||
                p.Key is not ("main" or "id_task")))
            return false;

        if (!query.TryGetValue("main", out var main) ||
            !string.Equals(main.ToString(), "task", StringComparison.Ordinal))
            return false;

        if (!query.TryGetValue("id_task", out var idTask))
            return false;

        return TryParseId(idTask.ToString(), out id);
    }

    private static bool TryParseId(string value, out int id)
    {
        id = 0;

        if (!value.All(char.IsAsciiDigit))
            return false;

        return int.TryParse(
            value,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out id
        ) && id > 0;
    }
}
