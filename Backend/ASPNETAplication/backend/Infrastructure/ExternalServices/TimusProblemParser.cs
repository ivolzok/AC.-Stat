using System.Text;
using System.Text.RegularExpressions;
using System.Web;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Backend.Application.ServicesDTOs;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Parsers;

namespace Backend.Infrastructure.ExternalServices;

internal sealed class TimusProblemParser : IProblemStatementParser
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TimusProblemParser> _logger;

    static TimusProblemParser()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public TimusProblemParser(HttpClient httpClient, ILogger<TimusProblemParser> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<ProblemDto> Parse(string problemUrl, CancellationToken ct)
    {
        var id = 0;
        var stage = "Read problem ID";
        try
        {
            var uri = new Uri(problemUrl);
            id = GetId(uri);
            stage = "Load document";
            var document = await LoadDocument(uri, ct);
            stage = "Read problem name";
            var name = GetName(document);
            stage = "Read difficulty";
            var difficulty = GetDifficulty(document);
            stage = "Read limits";
            var limits = document.QuerySelector(".problem_limits") ?? throw LoadFailed();
            stage = "Find problem statement";
            var root = document.QuerySelector("#problem_text") ?? throw LoadFailed();
            stage = "Read statement sections";
            var data = ReadStatement(root, limits, uri);

            ct.ThrowIfCancellationRequested();
            return new ProblemDto(id, name,
                data, difficulty, problemUrl);
        }
        catch (RequestException ex) when (ex.Error == RequestError.ServiceUnavailable)
        {
            if (!ct.IsCancellationRequested)
                _logger.LogWarning("Problem parsing failed. ProblemId: {ProblemId}; Stage: {Stage}", id, stage);
            throw;
        }
    }

    private async Task<IHtmlDocument> LoadDocument(Uri uri, CancellationToken ct)
    {
        var html = await _httpClient.GetStringAsync(uri, ct);
        ct.ThrowIfCancellationRequested();
        return new HtmlParser().ParseDocument(html);
    }

    private static int GetId(Uri uri)
{
    var query = HttpUtility.ParseQueryString(uri.Query);
    var space = query["space"];

    if (space is not null && space != "1")
        throw LoadFailed();

    if (!int.TryParse(query["num"], out var id) || id <= 0)
        throw LoadFailed();

    return id;
}

    private static string GetName(IHtmlDocument document)
    {
        var title = (document.QuerySelector(".problem_title") ?? throw LoadFailed()).TextContent.Trim();
        return Regex.Replace(title, @"^\d+\.\s*", "");
    }

    private static int GetDifficulty(IHtmlDocument document)
    {
        var body = document.Body ?? throw LoadFailed();
        var value = Regex.Match(body.TextContent,
            @"(?:Difficulty|Сложность)\s*:\s*(\d+)",
            RegexOptions.IgnoreCase).Groups[1].Value;
        if (!int.TryParse(value, out var difficulty))
            throw LoadFailed();
        return difficulty;
    }

    private static (string Time, string Memory) ReadLimits(IElement limits)
    {
        var time = Regex.Match(limits.TextContent,
            @"(?:Ограничение времени|Time limit)\s*:\s*(.+?)(?=\s*(?:Ограничение памяти|Memory limit)\s*:|$)",
            RegexOptions.IgnoreCase | RegexOptions.Singleline).Groups[1].Value.Trim();
        var memory = Regex.Match(limits.TextContent,
            @"(?:Ограничение памяти|Memory limit)\s*:\s*(.+)$",
            RegexOptions.IgnoreCase | RegexOptions.Singleline).Groups[1].Value.Trim();
        return (time, memory);
    }

    private static ProblemStatement ReadStatement(IElement root, IElement limits, Uri uri)
    {
        var (time, memory) = ReadLimits(limits);
        var sections = Enum.GetValues<Section>()
            .ToDictionary(section => section, _ => new List<string>());
        var examples = new List<ProblemExample>();
        ReadSections(root, sections, examples, uri);

        return new ProblemStatement(time, memory,
            string.Join("\n\n", sections[Section.Statement]),
            string.Join("\n\n", sections[Section.Input]),
            string.Join("\n\n", sections[Section.Output]),
            examples.ToArray(),
            string.Join("\n\n", sections[Section.Explanation]),
            string.Join("\n\n", sections[Section.Notes]));
    }

    private static void ReadSections(IElement root,
        Dictionary<Section, List<string>> sections, List<ProblemExample> examples, Uri uri)
    {
        var section = Section.Statement;
        foreach (var node in root.ChildNodes)
        {
            if (node is IElement element)
            {
                if (IsFooter(element))
                    break;

                if (GetSection(element) is { } next)
                {
                    section = next;
                    continue;
                }

                if (element.Matches("table.sample") &&
                    ReadExamples(element, examples, uri))
                    continue;
            }

            var text = ReadText(node, uri);
            if (text.Length != 0)
                sections[section].Add(text);
        }
    }

    private static bool IsFooter(IElement element)
    {
        return element.Matches(".problem_source, .problem_author, .problem_tags, " +
                               ".problem_links, .problem_footer, form");
    }

    private static Section? GetSection(IElement element)
    {
        if (element.LocalName != "h3" && !element.ClassList.Contains("problem_subtitle"))
            return null;

        return element.TextContent.Trim().TrimEnd(':').ToLowerInvariant() switch
        {
            "исходные данные" or "input" => Section.Input,
            "результат" or "output" => Section.Output,
            "пример" or "примеры" or "sample" or "samples" or "example" or "examples" => Section.Explanation,
            "пояснение к примеру" or "пояснение к примерам" or "пояснения к примеру" or
            "пояснения к примерам" or "sample explanation" or "example explanation" => Section.Explanation,
            "замечания" or "замечание" or "примечание" or "примечания" or "note" or "notes" => Section.Notes,
            _ => null
        };
    }

    private static bool ReadExamples(IElement table, List<ProblemExample> examples, Uri uri)
    {
        var rows = table.QuerySelectorAll("tr")
            .Select(row => row.Children.Where(cell => cell.LocalName == "td").ToArray())
            .Where(cells => cells.Length != 0).ToArray();

        if (rows.Length == 0 || rows.Any(cells => cells.Length != 2 ||
                                                  cells.Any(cell =>
                                                      cell.HasAttribute("rowspan") || cell.HasAttribute("colspan"))))
            return false;

        foreach (var cells in rows)
            examples.Add(new ProblemExample(ReadSample(cells[0], uri), ReadSample(cells[1], uri)));
        return true;
    }

    private static string ReadSample(IElement cell, Uri uri)
    {
        var pre = cell.QuerySelector("pre");
        return pre == null
            ? Render(cell, uri).Trim()
            : string.Concat(pre.ChildNodes.Select(node => Render(node, uri, true)));
    }

    private static string ReadText(INode node, Uri uri)
    {
        var text = Render(node, uri);
        return Regex.Replace(text, @" *\n *", "\n").Trim();
    }

    private static string Render(INode node, Uri uri, bool preserve = false)
    {
        if (node is IText text)
            return RenderText(text, preserve);
        if (node is not IElement element || element.LocalName is "script" or "style" or "form" or "iframe")
            return "";

        return RenderElement(element, uri, preserve);
    }

    private static string RenderText(IText text, bool preserve)
    {
        return (preserve ? text.TextContent : Regex.Replace(text.TextContent, @"[ \t\r\n\f]+", " "))
            .Replace('\u00a0', ' ');
    }

    private static string RenderElement(IElement element, Uri uri, bool preserve)
    {
        if (element.LocalName == "br")
            return "\n";
        if (element.LocalName == "img")
            return RenderImage(element, uri);
        if (element.LocalName == "tr")
            return RenderRow(element, uri, preserve);

        var content = string.Concat(element.ChildNodes.Select(child =>
            Render(child, uri, preserve || element.LocalName == "pre")));
        return element.LocalName switch
        {
            "sup" => content.Length > 1 ? $"^({content})" : $"^{content}",
            "sub" => content.Length > 1 ? $"_({content})" : $"_{content}",
            "p" or "div" or "pre" or "h3" => content + "\n",
            "li" => "- " + content + "\n",
            _ => content
        };
    }

    private static string RenderImage(IElement element, Uri uri)
    {
        var alt = element.GetAttribute("alt") ?? "Изображение";
        return Uri.TryCreate(uri, element.GetAttribute("src"), out var address) &&
               address.Scheme is "http" or "https"
            ? $"[{alt}: {address}]"
            : $"[{alt}]";
    }

    private static string RenderRow(IElement element, Uri uri, bool preserve)
    {
        return string.Join(" | ", element.Children
            .Where(cell => cell.LocalName is "td" or "th")
            .Select(cell => Render(cell, uri, preserve).Trim())) + "\n";
    }

    private static RequestException LoadFailed() => new(
        RequestError.ServiceUnavailable,
        "Не удалось загрузить задачу. Проверьте ссылку или попробуйте позже",
        title: "Не удалось загрузить задачу");

    private enum Section
    {
        Statement,
        Input,
        Output,
        Explanation,
        Notes
    }
}