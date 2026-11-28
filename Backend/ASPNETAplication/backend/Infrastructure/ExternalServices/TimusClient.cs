using System.Globalization;
using System.Net.Http.Headers;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Backend.Domain.Interfaces;
using Backend.Domain.Dto;
using Backend.Domain.Enums;

namespace Backend.Infrastructure.ExternalServices;

internal class TimusClient : IPlatformClient
{
    private static readonly HttpClient HttpClient;
    private static readonly HtmlParser Parser;
    private const string DateFormat = "HH:mm:ss d MMM yyyy";
    private const string Url = "https://acm.timus.ru/";

    static TimusClient()
    {
        HttpClient =  new HttpClient();
        HttpClient.Timeout = TimeSpan.FromSeconds(30);
        Parser =  new HtmlParser();
        HttpClient.DefaultRequestHeaders.AcceptLanguage.Add(new StringWithQualityHeaderValue("en-US"));
        HttpClient.DefaultRequestHeaders.AcceptLanguage.Add(new StringWithQualityHeaderValue("en", 0.9));
        HttpClient.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
    }
    
    public async Task<IReadOnlyList<SubmissionDto>> GetSubmissionsAsync(string accountUrl, int lastCheckedSubmissionId, CancellationToken ct)
    {
        try
        {
            var result = await GetSubmissions(accountUrl, lastCheckedSubmissionId, ct);
            return result;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException ex)
        {
            //_logger.LogWarning(ex, "Timus request failed for {Url}", currentUrl);
        }
        catch { }
        
        return Array.Empty<SubmissionDto>();
    }

    private static async Task<List<SubmissionDto>> GetSubmissions(string accountUrl, int lastCheckedSubmissionId, CancellationToken ct)
    {
        var result = new List<SubmissionDto>();
        var active = true;
        var currentUrl = accountUrl;
        while (currentUrl != null && active && !ct.IsCancellationRequested)
        {
            var response = await HttpClient.GetStringAsync(currentUrl, ct);
            var document = await Parser.ParseDocumentAsync(response);
            var submissions = document.QuerySelectorAll("table.status tr.even, table.status tr.odd");
            foreach (var submission in submissions)
            {
                if (!TryCreateSubmissionDto(submission, out var dto)) continue;
                if (dto.SubmissionId == lastCheckedSubmissionId)
                {
                    active = false;
                    break;
                }
                result.Add(dto);
            }
            currentUrl = GetNextPageLink(document);
        }
        return result;
    }

    private static string? GetNextPageLink(IHtmlDocument document)
    {
        var href = document.QuerySelectorAll("td.footer_right a")
            .Select(x => x.GetAttribute("href"))
            .FirstOrDefault(x => !string.IsNullOrEmpty(x) && x.Contains("from=", StringComparison.Ordinal));
        
        return (href == null) ? null : Url + href;
    }

    private static bool TryCreateSubmissionDto(IElement httpSubmissionElement, out SubmissionDto submissionDto)
    {
        submissionDto = default;
        
        if (!TryGetId(httpSubmissionElement, out var id)) return false;
        if (!TryGetDate(httpSubmissionElement, out var date)) return false;
        if (!TryGetProblemId(httpSubmissionElement, out var problemId)) return false;
        if (!TryGetStatus(httpSubmissionElement, out var status)) return false;
        
        submissionDto = new SubmissionDto(id, date, problemId, status);
        return true;
    }

    private static bool TryGetStatus(IElement httpSubmissionElement, out SolutionStatusType status)
    {
        status = default;
        
        var verdictNode = httpSubmissionElement.QuerySelector("td[class^='verdict']");
        var verdict = verdictNode?.TextContent.Trim() ?? string.Empty;
        
        if (string.IsNullOrEmpty(verdict)) return false;
        
        status = string.Equals(verdict, "Accepted", StringComparison.InvariantCultureIgnoreCase)
            ? SolutionStatusType.Success
            : SolutionStatusType.Failure;
        
        return true;
    }

    private static bool TryGetProblemId(IElement httpSubmissionElement, out int id)
    {
        id = -1;
        
        var problemNode = httpSubmissionElement.QuerySelector("td.problem a");
        var href = problemNode?.GetAttribute("href");

        if (string.IsNullOrEmpty(href)) return false;
        
        var queryParams = href.Split('&');
        var stringId = queryParams
            .FirstOrDefault(p => p.Contains("num="))
            ?.Replace("?", "")
            .Replace("num=", "");
        
        return  !string.IsNullOrEmpty(stringId) && int.TryParse(stringId, out id);
    }

    private static bool TryGetDate(IElement httpSubmissionElement, out DateTime date)
    {
        date = default;
        
        var nobrs = httpSubmissionElement.QuerySelectorAll("nobr").Select(x => x.TextContent);
        var stringDate = string.Join(" ", nobrs);
        
        return DateTime.TryParseExact(stringDate, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

    private static bool TryGetId(IElement httpSubmissionElement, out int id)
    {
        id = -1;
        
        var stringId = httpSubmissionElement.QuerySelector("td.id")?.TextContent;
        
        return !string.IsNullOrEmpty(stringId) && int.TryParse(stringId, out id) ;
    }
}