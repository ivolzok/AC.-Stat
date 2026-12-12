using System.Net;
using System.Globalization;
using System.Text;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Parsers;
using Backend.Application.ServicesDTOs;
using Backend.Domain.Enums;
using Microsoft.AspNetCore.WebUtilities;

namespace Backend.Infrastructure.ExternalServices;

internal sealed class AcmpClient : IPlatformClient
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _clientName;
    private readonly ILogger<AcmpClient> _logger;
    private int _requestDelayMs = 1000;
    private const int MaxRequestDelayMs = 60_000;
    private const string Url = "https://acmp.ru/";
    private const string DateFormat = "dd.MM.yyyy H:mm:ss";
    private static readonly TimeZoneInfo SubmissionTimeZone =
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Moscow");

    static AcmpClient()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    internal AcmpClient(IHttpClientFactory httpClientFactory, string clientName,
        ILogger<AcmpClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _clientName = clientName;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SubmissionDto>> GetSubmissionsAsync(
        string accountUrl, int lastCheckedSubmissionId, CancellationToken ct)
    {
        var currentUrl = BuildStatusUrl(accountUrl);
        var visited = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<SubmissionDto>();
        var parser = new HtmlParser();
        int? previousId = null;
        using var httpClient = _httpClientFactory.CreateClient(_clientName);

        while (currentUrl is not null)
        {
            ct.ThrowIfCancellationRequested();
            if (!visited.Add(currentUrl)) throw Unavailable("Pagination loop detected");

            var html = await LoadPageAsync(httpClient, currentUrl, ct);
            var document = await parser.ParseDocumentAsync(html, ct);
            var table = document.QuerySelector("table.main.refresh") ?? throw Unavailable("Submission table not found");
            var rows = table.QuerySelectorAll("tr.gray, tr.white");

            if (FillResultWithRowsUntilLastChecked(result, rows, lastCheckedSubmissionId, ref previousId, ct))
                return result;

            currentUrl = GetNextPageLink(document, currentUrl);
            if (rows.Length == 0 && currentUrl is not null) throw Unavailable("Empty page with next-page link");
        }

        ct.ThrowIfCancellationRequested();
        if (lastCheckedSubmissionId != 0) throw Unavailable("Saved submission cursor not found");
        return result;
    }

    private async Task<string> LoadPageAsync(HttpClient httpClient, string url, CancellationToken ct)
    {
        await Task.Delay(_requestDelayMs, ct);

        try
        {
            using var response = await httpClient.GetAsync(url, ct);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
            {
                _requestDelayMs = Math.Min(
                    (int)Math.Ceiling(_requestDelayMs * 1.5), MaxRequestDelayMs);

                var retryAfter = response.Headers.RetryAfter;
                var delay = retryAfter?.Delta ??
                    (retryAfter?.Date is DateTimeOffset date
                        ? date - DateTimeOffset.UtcNow
                        : TimeSpan.Zero);

                var retryAfterSeconds = (int)Math.Clamp(
                    Math.Ceiling(delay.TotalSeconds), 0, int.MaxValue);

                _logger.LogWarning(
                    "Platform returned HTTP 429. RequestDelayMs: {RequestDelayMs}; RetryAfterSeconds: {RetryAfterSeconds}",
                    _requestDelayMs, retryAfterSeconds);
                throw Unavailable(retryAfterSeconds: retryAfterSeconds);
            }

            response.EnsureSuccessStatusCode();
            return await response.Content.ReadAsStringAsync(ct);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning("Submission page HTTP request failed. StatusCode: {StatusCode}; Error: {Error}; Cause: {CauseType}",
                (int?)ex.StatusCode, ex.HttpRequestError, ex.GetBaseException().GetType().FullName);
            throw Unavailable();
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw Unavailable("Submission page request timed out or was canceled by the HTTP client");
        }
    }

    private bool FillResultWithRowsUntilLastChecked(
        List<SubmissionDto> result, IHtmlCollection<IElement> rows,
        int lastCheckedSubmissionId, ref int? previousId, CancellationToken ct)
    {
        foreach (var row in rows)
        {
            ct.ThrowIfCancellationRequested();
            var fields = row.QuerySelectorAll("td");
            if (fields.Length == 0 || !int.TryParse(fields[0].TextContent, out var id) || id <= 0)
                throw Unavailable("Invalid submission ID");
            if (previousId is int previous && id >= previous) throw Unavailable("Unexpected submission order");
            previousId = id;
            if (id == lastCheckedSubmissionId) return true;

            if (fields.Length < 6) continue;
            var verdict = fields[5].TextContent.Trim().ToLowerInvariant();
            if (IsPending(verdict))
            {
                result.Clear();
                continue;
            }

            if (string.IsNullOrEmpty(verdict) ||
                !TryGetDate(fields[1].TextContent, out var date) ||
                !TryGetProblemId(fields[3], out var problemId))
                continue;

            var status = verdict == "accepted"
                ? SolutionStatusType.Success
                : SolutionStatusType.Failure;

            result.Add(new SubmissionDto(id, date, problemId, status));
        }

        return false;
    }

    private string BuildStatusUrl(string accountUrl)
    {
        if (!Uri.TryCreate(accountUrl, UriKind.Absolute, out var uri) ||
            !QueryHelpers.ParseQuery(uri.Query).TryGetValue("id", out var values) ||
            values.Count != 1 || !int.TryParse(values[0], out var id) || id <= 0)
            throw Unavailable("Invalid account link or ID");

        return FormattableString.Invariant($"{Url}index.asp?main=status&id_mem={id}");
    }

    private string? GetNextPageLink(IHtmlDocument document, string currentUrl)
    {
        var href = document.QuerySelectorAll("td[align='right'] a")
            .Select(x => x.GetAttribute("href"))
            .FirstOrDefault(x => !string.IsNullOrEmpty(x) &&
                x.Contains("page=", StringComparison.Ordinal));

        if (href is null) return null;
        if (!Uri.TryCreate(new Uri(currentUrl), href, out var uri) ||
            uri.Scheme != "https" || uri.Host != new Uri(Url).Host ||
            !uri.IsDefaultPort || uri.UserInfo.Length != 0)
            throw Unavailable("Invalid next-page link");

        return uri.AbsoluteUri;
    }

    private static bool IsPending(string verdict) => verdict is
        "waiting" or "queued" or "queue" or "compiling" or "running" or "testing" or
        "judging" or "pending" or "in queue" or "waiting for judging";

    private static bool TryGetDate(string text, out DateTime date)
    {
        date = default;
        if (!DateTime.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var localDate))
            return false;

        if (SubmissionTimeZone.IsInvalidTime(localDate)) return false;
        date = TimeZoneInfo.ConvertTimeToUtc(localDate, SubmissionTimeZone);
        return true;
    }

    private static bool TryGetProblemId(IElement field, out int id)
    {
        id = -1;

        var href = field.QuerySelector("a")?.GetAttribute("href");
        if (string.IsNullOrEmpty(href)) return false;

        var queryParams = href[(href.IndexOf('?') + 1)..].Split('&');
        if (!queryParams.Contains("main=task") ||
            queryParams.Any(p => p.StartsWith("id_problem=", StringComparison.Ordinal)))
            return false;

        var stringId = queryParams
            .FirstOrDefault(p => p.StartsWith("id_task=", StringComparison.Ordinal))
            ?.Replace("id_task=", "");

        return !string.IsNullOrEmpty(stringId) &&
               int.TryParse(stringId, out id) && id > 0;
    }


    private RequestException Unavailable(string reason)
    {
        _logger.LogWarning("Submission history unavailable. Reason: {Reason}", reason);
        return Unavailable();
    }

    private static RequestException Unavailable(int? retryAfterSeconds = null) =>
        new(RequestError.ServiceUnavailable, "Не удалось загрузить посылки Acmp.",
            retryAfterSeconds: retryAfterSeconds);
}