using Tests.TestSupport;
using Microsoft.Extensions.Logging;
using Backend.Infrastructure.ExternalServices;
using Microsoft.Extensions.Logging.Abstractions;
using Backend.Application.Exceptions;
using Backend.Application.ServicesDTOs;
using System.Net;
using NUnit.Framework;

namespace Tests.Infrastructure.ExternalServices;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class TimusProblemParserTests
{
    private const string Url = "https://acm.timus.ru/problem.aspx?num=42";
    private const string Html = """
        <h1 class="problem_title">42. Example</h1><div class="problem_limits">Time limit: 1 s Memory limit: 64 MB</div><div>Difficulty: 80</div><div id="problem_text"><p>Statement</p><h3>Input</h3><p>Input text</p><h3>Output</h3><p>Output text</p><h3>Sample</h3><table class="sample"><tr><td><pre>1
        2</pre></td><td><pre>3</pre></td></tr></table><h3>Notes</h3><p>Note text</p><form></form><p>ignored</p></div>
        """;

    [Test]
    public async Task ParsesStatementSectionsAndSamples()
    {
        using var client = new HttpClient(new StubHttpMessageHandler(request =>
        {
            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo(Url));
            return StubHttpMessageHandler.Html(Html);
        }));
        var parser = new TimusProblemParser(client, NullLogger<TimusProblemParser>.Instance);

        var result = await parser.Parse(Url, CancellationToken.None).ConfigureAwait(false);

        Assert.That(result.Id, Is.EqualTo(42));
        Assert.That(result.Url, Is.EqualTo(Url));
        Assert.That(result.Name, Is.EqualTo("Example"));
        Assert.That(result.Difficulty, Is.EqualTo(80));
        Assert.That(result.Statement.TimeLimit, Is.EqualTo("1 s"));
        Assert.That(result.Statement.MemoryLimit, Is.EqualTo("64 MB"));
        Assert.That(result.Statement.Statement, Is.EqualTo("Statement"));
        Assert.That(result.Statement.Input, Is.EqualTo("Input text"));
        Assert.That(result.Statement.Output, Is.EqualTo("Output text"));
        Assert.That(result.Statement.Examples, Is.EqualTo(new[] { new ProblemExample("1\n2", "3") }));
        Assert.That(result.Statement.ExampleExplanation, Is.Empty);
        Assert.That(result.Statement.Notes, Is.EqualTo("Note text"));
    }

    [Test]
    public void RejectsMissingMarkup()
    {
        using var client = new HttpClient(
            new StubHttpMessageHandler(_ => StubHttpMessageHandler.Html("<html><body>missing</body></html>")));
        var parser = new TimusProblemParser(client, NullLogger<TimusProblemParser>.Instance);

        var error = Assert.ThrowsAsync<RequestException>(() => parser.Parse(Url, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(
            error.Message,
            Is.EqualTo("Не удалось загрузить задачу. Проверьте ссылку или попробуйте позже"));
        Assert.That(error.Title, Is.EqualTo("Не удалось загрузить задачу"));
    }

    [TestCase("https://acm.timus.ru/problem.aspx?num=0")]
    [TestCase("https://acm.timus.ru/problem.aspx?num=1&space=2")]
    public void RejectsInvalidProblemIdBeforeHttp(string url)
    {
        using var client = new HttpClient(
            new StubHttpMessageHandler(_ => throw new AssertionException("Unexpected HTTP call")));
        var parser = new TimusProblemParser(client, NullLogger<TimusProblemParser>.Instance);

        var error = Assert.ThrowsAsync<RequestException>(() => parser.Parse(url, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(
            error.Message,
            Is.EqualTo("Не удалось загрузить задачу. Проверьте ссылку или попробуйте позже"));
        Assert.That(error.Title, Is.EqualTo("Не удалось загрузить задачу"));
    }

    [Test]
    public void PropagatesHttpFailure()
    {
        using var client = new HttpClient(
            new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
        var parser = new TimusProblemParser(client, NullLogger<TimusProblemParser>.Instance);
        Assert.ThrowsAsync<HttpRequestException>(() => parser.Parse(Url, CancellationToken.None));
    }

    [Test]
    public void PropagatesCancellation()
    {
        using var client = new HttpClient(
            new StubHttpMessageHandler(_ => throw new AssertionException("Unexpected HTTP call")));
        var parser = new TimusProblemParser(client, NullLogger<TimusProblemParser>.Instance);
        Assert.CatchAsync<OperationCanceledException>(() => parser.Parse(Url, new CancellationToken(true)));
    }

    [Test]
    public async Task RendersInlineMathListsImagesAndBreaks()
    {
        var html = Html.Replace(
            "<p>Statement</p>",
            "<p>x<sup>12</sup> + a<sub>i</sub><br><img src=\"/image.png\" alt=\"Diagram\"></p><ul><li>one</li><li>two</li></ul>",
            StringComparison.Ordinal);
        using var client = new HttpClient(new StubHttpMessageHandler(_ => StubHttpMessageHandler.Html(html)));
        var parser = new TimusProblemParser(client, NullLogger<TimusProblemParser>.Instance);

        var result = await parser.Parse(Url, CancellationToken.None).ConfigureAwait(false);

        Assert.That(
            result.Statement.Statement,
            Is.EqualTo("x^(12) + a_i\n[Diagram: https://acm.timus.ru/image.png]\n\n- one\n- two"));
    }

    [Test]
    public void RejectsMissingDifficulty()
    {
        var html = Html.Replace("Difficulty: 80", "missing difficulty", StringComparison.Ordinal);
        using var client = new HttpClient(new StubHttpMessageHandler(_ => StubHttpMessageHandler.Html(html)));
        var parser = new TimusProblemParser(client, NullLogger<TimusProblemParser>.Instance);

        var error = Assert.ThrowsAsync<RequestException>(() => parser.Parse(Url, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(
            error.Message,
            Is.EqualTo("Не удалось загрузить задачу. Проверьте ссылку или попробуйте позже"));
        Assert.That(error.Title, Is.EqualTo("Не удалось загрузить задачу"));
    }

    private static async Task<ProblemDto> ParseHtml(string html, string url = Url)
    {
        using var client = new HttpClient(new StubHttpMessageHandler(_ => StubHttpMessageHandler.Html(html)));
        var parser = new TimusProblemParser(client, NullLogger<TimusProblemParser>.Instance);
        return await parser.Parse(url, CancellationToken.None).ConfigureAwait(false);
    }

    [TestCase("Input", "исходные данные:")]
    [TestCase("Input", "input:")]
    [TestCase("Output", "результат:")]
    [TestCase("Sample", "пример:")]
    [TestCase("Sample", "пояснение к примеру:")]
    [TestCase("Notes", "замечания:")]
    public async Task RecognizesAlternativeSectionHeadings(string original, string alternative)
    {
        var html = Html.Replace($"<h3>{original}</h3>", $"<h3>{alternative}</h3>", StringComparison.Ordinal);

        var result = await ParseHtml(html).ConfigureAwait(false);

        Assert.That(result.Statement.Statement, Is.EqualTo("Statement"));
        Assert.That(result.Statement.Input, Is.EqualTo("Input text"));
        Assert.That(result.Statement.Output, Is.EqualTo("Output text"));
        Assert.That(result.Statement.Examples, Is.EqualTo(new[] { new ProblemExample("1\n2", "3") }));
        Assert.That(result.Statement.Notes, Is.EqualTo("Note text"));
    }

    [Test]
    public async Task PreservesPreformattedSamplesAndRendersPlainCells()
    {
        var html = Html.Replace(
            "</table><h3>Notes</h3>",
            "<tr><td>  x  y  </td><td><pre><span>1  2</span>\n 3</pre></td></tr></table><h3>Notes</h3>",
            StringComparison.Ordinal);

        var result = await ParseHtml(html).ConfigureAwait(false);

        Assert.That(
            result.Statement.Examples,
            Is.EqualTo(new[]
            {
                new ProblemExample("1\n2", "3"),
                new ProblemExample("x y", "1  2\n 3")
            }));
    }

    [TestCase("<tr><td>broken</td></tr>")]
    [TestCase("<tr><td colspan='2'>broken</td><td>extra</td></tr>")]
    public async Task MalformedSampleTableIsRenderedAsText(string malformedRow)
    {
        var html = Html.Replace(
            "</table><h3>Notes</h3>",
            malformedRow + "</table><h3>Notes</h3>",
            StringComparison.Ordinal);

        var result = await ParseHtml(html).ConfigureAwait(false);

        Assert.That(result.Statement.Examples, Is.Empty);
        Assert.That(result.Statement.ExampleExplanation, Does.Contain("broken"));
    }

    [Test]
    public async Task RendersTableHeadersAndPreservesRowSeparators()
    {
        var html = Html.Replace(
            "<p>Statement</p>",
            "<table><tr><th> A </th><th>B</th></tr><tr><td> C </td><td>D</td></tr></table>",
            StringComparison.Ordinal);

        var result = await ParseHtml(html).ConfigureAwait(false);

        Assert.That(result.Statement.Statement, Is.EqualTo("A | B\nC | D"));
    }

    [Test]
    public async Task IgnoresNonContentNodesAndRendersMathAndImages()
    {
        var html = Html.Replace(
            "<p>Statement</p>",
            "<div>A   B&nbsp;C<!--hidden--><script>hidden</script><style>hidden</style><iframe>hidden</iframe><form>hidden</form><br>x<sup>2</sup> y<sub>12</sub><br><img src='http://example.test/a.png'><img src='data:image/png;base64,abc' alt='local'></div>",
            StringComparison.Ordinal);

        var result = await ParseHtml(html).ConfigureAwait(false);

        Assert.That(
            result.Statement.Statement,
            Is.EqualTo("A B C\nx^2 y_(12)\n[Изображение: http://example.test/a.png][local]"));
    }

    [Test]
    public async Task ReadsRussianLimitsAndSubtitleMarkupWithSpaceOne()
    {
        var html = Html.Replace(
            "Time limit: 1 s Memory limit: 64 MB",
            "ограничение времени: 1\nсек Ограничение памяти: 64\nМБ",
            StringComparison.Ordinal)
            .Replace(
                "<h3>Input</h3>",
                "<div class='problem_subtitle'>Исходные данные:</div>",
                StringComparison.Ordinal);

        var result = await ParseHtml(html, Url + "&space=1").ConfigureAwait(false);

        Assert.That(result.Statement.TimeLimit, Is.EqualTo("1\nсек"));
        Assert.That(result.Statement.MemoryLimit, Is.EqualTo("64\nМБ"));
        Assert.That(result.Statement.Input, Is.EqualTo("Input text"));
    }

    [TestCase("problem_source")]
    [TestCase("problem_footer")]
    public async Task StopsAtMetadataFooter(string cssClass)
    {
        var html = Html.Replace(
            "<form></form>",
            $"<div class='{cssClass}'>metadata</div>",
            StringComparison.Ordinal);

        var result = await ParseHtml(html).ConfigureAwait(false);

        Assert.That(result.Statement.Notes, Is.EqualTo("Note text"));
    }

    [Test]
    public async Task PreservesSignificantWhitespaceAtSampleBoundaries()
    {
        var html = Html.Replace(
            "<td><pre>3</pre></td>",
            "<td><pre> 3  \n 4 </pre></td>",
            StringComparison.Ordinal);

        var result = await ParseHtml(html).ConfigureAwait(false);

        Assert.That(result.Statement.Examples, Is.EqualTo(new[] { new ProblemExample("1\n2", " 3  \n 4 ") }));
    }

}
