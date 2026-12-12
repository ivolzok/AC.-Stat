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

internal sealed class AcmpProblemParser : IProblemStatementParser
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<AcmpProblemParser> _logger;

    static AcmpProblemParser()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public AcmpProblemParser(HttpClient httpClient, ILogger<AcmpProblemParser> logger)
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
            stage = "Find problem statement";
            var root = FindRoot(document);
            stage = "Read problem name";
            var name = (root.QuerySelector("h1") ?? throw LoadFailed()).TextContent.Trim();
            stage = "Read limits";
            var limits = FindLimits(root);
            stage = "Read difficulty";
            var difficulty = GetDifficulty(limits);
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
        var bytes = await _httpClient.GetByteArrayAsync(uri, ct);
        ct.ThrowIfCancellationRequested();
        return new HtmlParser().ParseDocument(DecodeHtml(bytes));
    }

    private static int GetId(Uri uri)
    {
        var query = HttpUtility.ParseQueryString(uri.Query);

        if (uri.AbsolutePath is not ("/index.asp" or "/") ||
            query["main"] != "task" ||
            query["id_problem"] is not null)
            throw LoadFailed();

        if (!int.TryParse(query["id_task"], out var id) || id <= 0)
            throw LoadFailed();

        return id;
    }

    private static IElement FindRoot(IHtmlDocument document)
    {
        return document.QuerySelector(
            "tr[valign='top'] > td[background='/images/notepad2.gif']") ?? throw LoadFailed();
    }

    private static IElement FindLimits(IElement root)
    {
        return root.QuerySelectorAll("center > i").FirstOrDefault(element =>
            element.TextContent.Contains("Время:") &&
            element.TextContent.Contains("Память:")) ?? throw LoadFailed();
    }

    private static int GetDifficulty(IElement limits)
    {
        var value = Regex.Match(limits.TextContent,
            @"[СC]ложность\s*:\s*([0-9]+)\s*%",
            RegexOptions.IgnoreCase).Groups[1].Value;
        if (!int.TryParse(value, out var difficulty))
            throw LoadFailed();
        return difficulty;
    }

    private static (string Time, string Memory) ReadLimits(IElement limits)
    {
        var text = limits.TextContent.Replace('\u00a0', ' ');
        var time = Regex.Match(text, @"Время\s*:\s*(.*?)\s*Память\s*:",
            RegexOptions.Singleline).Groups[1].Value.Trim();
        var memory = Regex.Match(text, @"Память\s*:\s*(.*?)\s*[СC]ложность\s*:",
            RegexOptions.Singleline | RegexOptions.IgnoreCase).Groups[1].Value.Trim();
        return (time, memory);
    }

    private static string DecodeHtml(byte[] bytes)
    {
        try
        {
            return new UTF8Encoding(false, true).GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            return Encoding.GetEncoding(1251).GetString(bytes);
        }
    }

    private static ProblemStatement ReadStatement(IElement root, IElement limits, Uri uri)
    {
        var (time, memory) = ReadLimits(limits);
        var sections = Enum.GetValues<Section>()
            .ToDictionary(section => section, _ => new List<string>());
        var examples = new List<ProblemExample>();
        ReadSections(root, limits, sections, examples, uri);

        return new ProblemStatement(time, memory,
            string.Join("\n\n", sections[Section.Statement]),
            string.Join("\n\n", sections[Section.Input]),
            string.Join("\n\n", sections[Section.Output]),
            examples.ToArray(),
            string.Join("\n\n", sections[Section.Explanation]),
            string.Join("\n\n", sections[Section.Notes]));
    }

    private static void ReadSections(IElement root, IElement limits,
        Dictionary<Section, List<string>> sections, List<ProblemExample> examples, Uri uri)
    {
        var section = Section.Statement;
        var start = FindLimitsContainer(root, limits);
        for (var node = start.NextSibling; node != null; node = node.NextSibling)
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

                if (element.Matches("table.main") && section == Section.Explanation &&
                    ReadExamples(element, examples, uri))
                    continue;
            }

            var text = ReadText(node, uri);
            if (text.Length != 0)
                sections[section].Add(text);
        }
    }

    private static IElement FindLimitsContainer(IElement root, IElement limits)
    {
        var start = limits.ParentElement ?? throw LoadFailed();
        while (start.ParentElement != root)
            start = start.ParentElement ?? throw LoadFailed();
        return start;
    }

    private static bool IsFooter(IElement element)
    {
        return element.LocalName == "form" || (element.LocalName == "h4" &&
                                               (element.TextContent.Contains("Для отправки",
                                                    StringComparison.OrdinalIgnoreCase) ||
                                                element.QuerySelector("a[href*='main=']") != null));
    }

    private static Section? GetSection(IElement element)
    {
        if (element.LocalName is not ("h2" or "h3" or "h4"))
            return null;

        return element.TextContent.Trim().TrimEnd(':').ToLowerInvariant() switch
        {
            "входные данные" or "вход" => Section.Input,
            "выходные данные" or "выход" => Section.Output,
            "пример" or "примеры" => Section.Explanation,
            "пояснение к примеру" or "пояснение к примерам" or "пояснения к примеру" or
                "пояснения к примерам" or "разбор примера" => Section.Explanation,
            "примечание" or "примечания" or "замечание" or "замечания" => Section.Notes,
            _ => null
        };
    }

    private static bool ReadExamples(IElement table, List<ProblemExample> examples, Uri uri)
    {
        var rows = table.QuerySelectorAll("tr")
            .Select(row => row.Children.Where(cell => cell.LocalName == "td").ToArray())
            .Where(cells => cells.Length != 0).ToArray();

        if (rows.Length == 0 || rows.Any(cells => cells.Length != 3 ||
                                                  cells.Any(cell =>
                                                      cell.HasAttribute("rowspan") || cell.HasAttribute("colspan"))) ||
            rows.Where((cells, i) => cells[0].TextContent.Trim() != (i + 1).ToString()).Any())
            return false;

        foreach (var cells in rows)
            examples.Add(new ProblemExample(ReadSample(cells[1], uri), ReadSample(cells[2], uri)));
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
            "p" or "div" or "pre" or "h2" or "h3" or "h4" => content + "\n",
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