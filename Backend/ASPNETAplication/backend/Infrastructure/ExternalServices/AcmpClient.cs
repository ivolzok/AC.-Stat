using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Backend.Domain.Dto;
using Backend.Domain.Enums;
using Backend.Domain.Interfaces;

namespace Backend.Infrastructure.ExternalServices;

internal class AcmpClient : IPlatformClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<AcmpClient> _logger;
    private static readonly HtmlParser Parser = new();
    private const string DateFormat = "dd.MM.yyyy HH:mm:ss";
    private const string Url = "https://acmp.ru/";

    internal AcmpClient(HttpClient httpClient, ILogger<AcmpClient> logger)
    {
        _httpClient =  httpClient;
        _logger = logger;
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
            _logger.LogWarning(ex, "Acmp request failed for {Url}", accountUrl);
        }
        catch { }
        
        return Array.Empty<SubmissionDto>();
    }

    private async Task<List<SubmissionDto>> GetSubmissions(string accountUrl, int lastCheckedSubmissionId, CancellationToken ct)
    {
        var result = new List<SubmissionDto>();
        var active = true;
        var currentUrl = accountUrl;
        while (currentUrl != null && active && !ct.IsCancellationRequested)
        {
            var response = await _httpClient.GetStringAsync(currentUrl, ct);
            var document = await Parser.ParseDocumentAsync(response);
            var submissions = document.QuerySelectorAll("table.main.refresh tr.gray, table.main.refresh tr.white");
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
        var href = document.QuerySelectorAll("td[align='right'] a")
            .Select(x => x.GetAttribute("href"))
            .FirstOrDefault(x => !string.IsNullOrEmpty(x) && x.Contains("page=", StringComparison.Ordinal));
        
        return (href == null) ? null : Url + href;
    }

    private static bool TryCreateSubmissionDto(IElement httpSubmissionElement, out SubmissionDto submissionDto)
    {
        submissionDto = default;
        
        var fields = httpSubmissionElement.QuerySelectorAll("td");
        if (fields.Length < 6) return false;
        
        if (!int.TryParse(fields[0].TextContent, out var id)) return false;
        
        if (!DateTime.TryParseExact(fields[1].TextContent, DateFormat, 
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) return false;
        
        if (!int.TryParse(fields[3].TextContent.TrimStart('0'), out var problemId)) return false;
        // на сайте проблемы дополняются до 4 символов нулями слева и id в url задачи может не совпадать с ее номером
        
        var status = fields[5].TextContent.Equals("Accepted", StringComparison.OrdinalIgnoreCase)
            ? SolutionStatusType.Success
            : SolutionStatusType.Failure;
        
        submissionDto = new SubmissionDto(id, date, problemId, status);
        return true;
    }
}