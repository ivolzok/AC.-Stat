using Tests.TestSupport;
using Microsoft.Extensions.Logging;
using System.Text;
using Backend.Infrastructure.ExternalServices;
using Microsoft.Extensions.Logging.Abstractions;
using Backend.Application.Exceptions;
using Backend.Application.ServicesDTOs;
using System.Net;
using NUnit.Framework;

namespace Tests.Infrastructure.ExternalServices;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class AcmpProblemParserTests
{
    private const string Url = "https://acmp.ru/index.asp?main=task&id_task=42";
    private const string Html = """
        <table><tr valign="top"><td background="/images/notepad2.gif"><h1>Example</h1><center><i>Время: 1 s Память: 64 MB Сложность: 80%</i></center><p>Statement</p><h3>Входные данные</h3><p>Input text</p><h3>Выходные данные</h3><p>Output text</p><h3>Пример</h3><table class="main"><tr><td>1</td><td><pre>1
        2</pre></td><td><pre>3</pre></td></tr></table><h3>Примечание</h3><p>Note text</p><form></form><p>ignored</p></td></tr></table>
        """;

    [Test]
    public async Task ParsesStatementSectionsAndSamples()
    {
        using var client = new HttpClient(new StubHttpMessageHandler(request =>
        {
            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo(Url));
            return StubHttpMessageHandler.Html(Html);
        }));
        var parser = new AcmpProblemParser(client, NullLogger<AcmpProblemParser>.Instance);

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
        var parser = new AcmpProblemParser(client, NullLogger<AcmpProblemParser>.Instance);

        var error = Assert.ThrowsAsync<RequestException>(() => parser.Parse(Url, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(
            error.Message,
            Is.EqualTo("Не удалось загрузить задачу. Проверьте ссылку или попробуйте позже"));
        Assert.That(error.Title, Is.EqualTo("Не удалось загрузить задачу"));
    }

    [TestCase("https://acmp.ru/index.asp?main=task&id_task=0")]
    [TestCase("https://acmp.ru/index.asp?main=wrong&id_task=1")]
    public void RejectsInvalidProblemIdBeforeHttp(string url)
    {
        using var client = new HttpClient(
            new StubHttpMessageHandler(_ => throw new AssertionException("Unexpected HTTP call")));
        var parser = new AcmpProblemParser(client, NullLogger<AcmpProblemParser>.Instance);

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
        var parser = new AcmpProblemParser(client, NullLogger<AcmpProblemParser>.Instance);
        Assert.ThrowsAsync<HttpRequestException>(() => parser.Parse(Url, CancellationToken.None));
    }

    [Test]
    public void PropagatesCancellation()
    {
        using var client = new HttpClient(
            new StubHttpMessageHandler(_ => throw new AssertionException("Unexpected HTTP call")));
        var parser = new AcmpProblemParser(client, NullLogger<AcmpProblemParser>.Instance);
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
        var parser = new AcmpProblemParser(client, NullLogger<AcmpProblemParser>.Instance);

        var result = await parser.Parse(Url, CancellationToken.None).ConfigureAwait(false);

        Assert.That(
            result.Statement.Statement,
            Is.EqualTo("x^(12) + a_i\n[Diagram: https://acmp.ru/image.png]\n\n- one\n- two"));
    }

    [Test]
    public void RejectsMissingDifficulty()
    {
        var html = Html.Replace("Сложность: 80%", "missing difficulty", StringComparison.Ordinal);
        using var client = new HttpClient(new StubHttpMessageHandler(_ => StubHttpMessageHandler.Html(html)));
        var parser = new AcmpProblemParser(client, NullLogger<AcmpProblemParser>.Instance);

        var error = Assert.ThrowsAsync<RequestException>(() => parser.Parse(Url, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(
            error.Message,
            Is.EqualTo("Не удалось загрузить задачу. Проверьте ссылку или попробуйте позже"));
        Assert.That(error.Title, Is.EqualTo("Не удалось загрузить задачу"));
    }

    [Test]
    public async Task DecodesWindows1251Html()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var bytes = Encoding.GetEncoding(1251).GetBytes(Html.Replace(
            "Example",
            "Задача",
            StringComparison.Ordinal));
        using var client = new HttpClient(
            new StubHttpMessageHandler(
                _ => new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new ByteArrayContent(bytes)
                }));
        var parser = new AcmpProblemParser(client, NullLogger<AcmpProblemParser>.Instance);

        var result = await parser.Parse(Url, CancellationToken.None).ConfigureAwait(false);

        Assert.That(result.Name, Is.EqualTo("Задача"));
        Assert.That(result.Statement.Input, Is.EqualTo("Input text"));
    }

    private static async Task<ProblemDto> ParseHtml(string html, string url = Url)
    {
        using var client = new HttpClient(new StubHttpMessageHandler(_ => StubHttpMessageHandler.Html(html)));
        var parser = new AcmpProblemParser(client, NullLogger<AcmpProblemParser>.Instance);
        return await parser.Parse(url, CancellationToken.None).ConfigureAwait(false);
    }

    [TestCase("Входные данные", "вход:")]
    [TestCase("Выходные данные", "выход:")]
    [TestCase("Пример", "пояснение к примеру:")]
    [TestCase("Примечание", "замечание:")]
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
            "</table><h3>Примечание</h3>",
            "<tr><td>2</td><td>  x  y  </td><td><pre><span>1  2</span>\n 3</pre></td></tr></table><h3>Примечание</h3>",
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
    [TestCase("<tr><td>2</td><td colspan='2'>broken</td><td>extra</td></tr>")]
    public async Task MalformedSampleTableIsRenderedAsText(string malformedRow)
    {
        var html = Html.Replace(
            "</table><h3>Примечание</h3>",
            malformedRow + "</table><h3>Примечание</h3>",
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
    public async Task SkipsUnrelatedLimitsAndAcceptsRootUrlAndAlternateHeadingTags()
    {
        var html = Html.Replace(
            "<center><i>Время:",
            "<center><i>Время: unrelated</i><i>Память: unrelated</i><i>Время:",
            StringComparison.Ordinal)
            .Replace("64 MB Сложность:", "64\nMB сложность:", StringComparison.Ordinal)
            .Replace("<h3>Входные данные</h3>", "<h2>Вход:</h2>", StringComparison.Ordinal)
            .Replace("<h3>Выходные данные</h3>", "<h4>Выход:</h4>", StringComparison.Ordinal);

        var result = await ParseHtml(html, "https://acmp.ru/?main=task&id_task=42").ConfigureAwait(false);

        Assert.That(result.Statement.TimeLimit, Is.EqualTo("1 s"));
        Assert.That(result.Statement.MemoryLimit, Is.EqualTo("64\nMB"));
        Assert.That(result.Statement.Input, Is.EqualTo("Input text"));
        Assert.That(result.Statement.Output, Is.EqualTo("Output text"));
    }

    [TestCase("<h4>Для отправки решения</h4>")]
    public async Task StopsAtSubmitFooter(string footer)
    {
        var html = Html.Replace("<form></form>", footer, StringComparison.Ordinal);

        var result = await ParseHtml(html).ConfigureAwait(false);

        Assert.That(result.Statement.Notes, Is.EqualTo("Note text"));
    }

    [Test]
    public async Task TableOutsideExampleSectionRemainsStatementText()
    {
        var html = Html.Replace(
            "<p>Statement</p>",
            "<table class='main'><tr><td>1</td><td>A</td><td>B</td></tr></table>",
            StringComparison.Ordinal);

        var result = await ParseHtml(html).ConfigureAwait(false);

        Assert.That(result.Statement.Statement, Is.EqualTo("1 | A | B"));
        Assert.That(result.Statement.Examples, Is.EqualTo(new[] { new ProblemExample("1\n2", "3") }));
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
