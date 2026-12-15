using System.Diagnostics;
using Tests.TestSupport;
using Microsoft.Extensions.Logging;
using Backend.Infrastructure.ExternalServices;
using Backend.Application.Exceptions;
using System.Net;
using System.Net.Http.Headers;
using Backend.Application.ServicesDTOs;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure.ExternalServices;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class AcmpClientTests
{
    private const string Account = "https://acmp.ru/index.asp?main=user&id=7";
    private const string StatusUrl = "https://acmp.ru/index.asp?main=status&id_mem=7";
    private readonly Mock<IHttpClientFactory> _factory = new(MockBehavior.Strict);
    private readonly RecordingLogger<AcmpClient> _logger = new();

    private AcmpClient CreateClient(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        _factory.Setup(x => x.CreateClient("test"))
            .Returns(() => new HttpClient(new StubHttpMessageHandler(respond)));
        return new AcmpClient(_factory.Object, "test", _logger);
    }

    private static string Row(int id, string verdict) => FormattableString.Invariant($"""<tr class="gray"><td>{id}</td><td>02.01.2026 12:34:56</td><td>user</td><td><a href="index.asp?main=task&amp;id_task=42">42</a></td><td>lang</td><td>{verdict}</td></tr>""");
    private static string Table(string rows) => $"""<table class="main refresh">{rows}</table>""";

    [Test]
    public async Task ReadsVerdictsAndUtcDateUntilCursor()
    {
        var client = CreateClient(request =>
        {
            Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo(StatusUrl));
            return StubHttpMessageHandler.Html(
                Table(Row(12, "Accepted") + Row(11, "Wrong answer") + Row(10, "Accepted") + Row(9, "Accepted")));
        });

        var result = await client.GetSubmissionsAsync(Account, 10, CancellationToken.None).ConfigureAwait(false);

        Assert.That(
            result,
            Is.EqualTo(new[]
            {
                new SubmissionDto(
                    12,
                    new DateTime(2026, 1, 2, 9, 34, 56, DateTimeKind.Utc),
                    42,
                    SolutionStatusType.Success),
                new SubmissionDto(
                    11,
                    new DateTime(2026, 1, 2, 9, 34, 56, DateTimeKind.Utc),
                    42,
                    SolutionStatusType.Failure)
            }));

        _factory.Verify(x => x.CreateClient("test"), Times.Once);
    }

    [TestCase("waiting")]
    [TestCase("running")]
    public async Task PendingSubmissionDiscardsNewerResults(string verdict)
    {
        var client = CreateClient(
            _ => StubHttpMessageHandler.Html(Table(Row(12, "Accepted") + Row(11, verdict) + Row(10, "Accepted"))));

        var result = await client.GetSubmissionsAsync(Account, 0, CancellationToken.None).ConfigureAwait(false);

        Assert.That(result.Select(x => x.SubmissionId), Is.EqualTo(new[] { 10 }));
    }

    [Test]
    public async Task FollowsPagination()
    {
        var stopwatch = Stopwatch.StartNew();
        var calls = 0;
        var client = CreateClient(request =>
        {
            calls++;
            if (calls == 1)
            {
                Assert.That(request.RequestUri!.AbsoluteUri, Is.EqualTo(StatusUrl));
                return StubHttpMessageHandler.Html(
                    Table(Row(12, "Accepted")) + """<table><tr><td align="right"><a href="index.asp?main=status&amp;id_mem=7&amp;page=2">Next</a></td></tr></table>""");
            }
            Assert.That(calls, Is.EqualTo(2));
            Assert.That(request.RequestUri!.Query, Does.Contain("page=2"));
            return StubHttpMessageHandler.Html(Table(Row(11, "Wrong answer") + Row(10, "Accepted")));
        });

        var result = await client.GetSubmissionsAsync(Account, 10, CancellationToken.None).ConfigureAwait(false);

        Assert.That(result.Select(x => x.SubmissionId), Is.EqualTo(new[] { 12, 11 }));
        Assert.That(calls, Is.EqualTo(2));
        Assert.That(stopwatch.Elapsed, Is.GreaterThanOrEqualTo(TimeSpan.FromMilliseconds(1800)));
    }

    [Test]
    public void RejectsMissingCursor()
    {
        var client = CreateClient(_ => StubHttpMessageHandler.Html(Table(Row(12, "Accepted"))));

        var error = Assert.ThrowsAsync<RequestException>(
            () => client.GetSubmissionsAsync(Account, 10, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(error.Message, Is.EqualTo("Не удалось загрузить посылки Acmp."));
        AssertUnavailableReason("Saved submission cursor not found");
    }

    [TestCase(12)]
    [TestCase(13)]
    public void RejectsDuplicateOrAscendingIds(int secondId)
    {
        var client = CreateClient(
            _ => StubHttpMessageHandler.Html(Table(Row(12, "Accepted") + Row(secondId, "Accepted"))));

        var error = Assert.ThrowsAsync<RequestException>(
            () => client.GetSubmissionsAsync(Account, 0, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(error.Message, Is.EqualTo("Не удалось загрузить посылки Acmp."));
        AssertUnavailableReason("Unexpected submission order");
    }

    [Test]
    public async Task ReturnsEmptyHistory()
    {
        var client = CreateClient(_ => StubHttpMessageHandler.Html(Table("")));

        var result = await client.GetSubmissionsAsync(Account, 0, CancellationToken.None).ConfigureAwait(false);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public void RejectsInvalidMarkup()
    {
        var client = CreateClient(_ => StubHttpMessageHandler.Html("<html>missing table</html>"));

        var error = Assert.ThrowsAsync<RequestException>(
            () => client.GetSubmissionsAsync(Account, 0, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(error.Message, Is.EqualTo("Не удалось загрузить посылки Acmp."));
        AssertUnavailableReason("Submission table not found");
    }

    [Test]
    public void MapsHttpErrors()
    {
        var client = CreateClient(
            _ => new HttpResponseMessage(HttpStatusCode.BadGateway)
            {
                Content = new StringContent(Table(Row(12, "Accepted")))
            });

        var error = Assert.ThrowsAsync<RequestException>(
            () => client.GetSubmissionsAsync(Account, 0, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(error.Message, Is.EqualTo("Не удалось загрузить посылки Acmp."));
        var entry = _logger.Entries.Single();
        Assert.That(entry.Level, Is.EqualTo(LogLevel.Warning));
        Assert.That(entry.Properties["StatusCode"], Is.EqualTo(502));
        Assert.That(entry.Message, Does.StartWith("Submission page HTTP request failed. StatusCode: 502;"));
    }

    [Test]
    public void MapsRateLimitAndRetryAfter()
    {
        var client = CreateClient(_ =>
        {
            var response = new HttpResponseMessage(HttpStatusCode.TooManyRequests);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(123));
            return response;
        });

        var error = Assert.ThrowsAsync<RequestException>(
            () => client.GetSubmissionsAsync(Account, 0, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(error.Message, Is.EqualTo("Не удалось загрузить посылки Acmp."));
        Assert.That(error.RetryAfterSeconds, Is.EqualTo(123));
        var entry = _logger.Entries.Single();
        Assert.That(entry.Level, Is.EqualTo(LogLevel.Warning));
        Assert.That(entry.Properties["RequestDelayMs"], Is.EqualTo(1500));
        Assert.That(entry.Properties["RetryAfterSeconds"], Is.EqualTo(123));
        Assert.That(
            entry.Message,
            Is.EqualTo("Platform returned HTTP 429. RequestDelayMs: 1500; RetryAfterSeconds: 123"));
    }

    [TestCase("relative")]
    [TestCase("https://example.test/?id=1&id=2")]
    public void RejectsInvalidAccountWithoutHttp(string account)
    {
        var client = new AcmpClient(_factory.Object, "test", _logger);

        var error = Assert.ThrowsAsync<RequestException>(
            () => client.GetSubmissionsAsync(account, 0, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(error.Message, Is.EqualTo("Не удалось загрузить посылки Acmp."));

        _factory.VerifyNoOtherCalls();
        AssertUnavailableReason("Invalid account link or ID");
    }

    [Test]
    public void CancelsBeforeSendingRequest()
    {
        var client = CreateClient(_ => throw new AssertionException("Unexpected HTTP call"));
        Assert.CatchAsync<OperationCanceledException>(
            () => client.GetSubmissionsAsync(Account, 0, new CancellationToken(true)));
    }

    [Test]
    public async Task SkipsMalformedDatesAndUnsupportedProblems()
    {
        var badDate = Row(14, "Accepted").Replace(
            "02.01.2026 12:34:56",
            "invalid date",
            StringComparison.Ordinal);
        var badProblem = Row(13, "Accepted").Replace("id_task=42", "id_problem=42", StringComparison.Ordinal);
        var client = CreateClient(_ => StubHttpMessageHandler.Html(Table(badDate + badProblem + Row(12, "Accepted"))));

        var result = await client.GetSubmissionsAsync(Account, 0, CancellationToken.None).ConfigureAwait(false);

        Assert.That(result.Select(x => x.SubmissionId), Is.EqualTo(new[] { 12 }));
    }

    [Test]
    public void MapsRateLimitWithoutRetryHeader()
    {
        var client = CreateClient(_ => new HttpResponseMessage(HttpStatusCode.TooManyRequests));

        var error = Assert.ThrowsAsync<RequestException>(
            () => client.GetSubmissionsAsync(Account, 0, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(error.Message, Is.EqualTo("Не удалось загрузить посылки Acmp."));
        Assert.That(error.RetryAfterSeconds, Is.Zero);
    }

    [Test]
    public void RejectsInvalidSubmissionId()
    {
        var client = CreateClient(_ => StubHttpMessageHandler.Html(Table(Row(0, "Accepted"))));

        var error = Assert.ThrowsAsync<RequestException>(
            () => client.GetSubmissionsAsync(Account, 0, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(error.Message, Is.EqualTo("Не удалось загрузить посылки Acmp."));
        AssertUnavailableReason("Invalid submission ID");
    }

    private void AssertUnavailableReason(string reason)
    {
        var entry = _logger.Entries.Single();
        Assert.That(entry.Level, Is.EqualTo(LogLevel.Warning));
        Assert.That(entry.Properties["Reason"], Is.EqualTo(reason));
        Assert.That(entry.Message, Is.EqualTo("Submission history unavailable. Reason: " + reason));
    }

    private static string NextLink(string href) => $"""<table><tr><td align="right"><a href="{href}">Next</a></td></tr></table>""";

    [TestCase("http://acmp.ru/?page=2")]
    [TestCase("https://other.example/?page=2")]
    [TestCase("https://acmp.ru:444/?page=2")]
    [TestCase("https://user@acmp.ru/?page=2")]
    public void RejectsUntrustedPaginationBeforeRequest(string href)
    {
        var calls = 0;
        var client = CreateClient(_ =>
        {
            calls++;
            Assert.That(calls, Is.EqualTo(1));
            return StubHttpMessageHandler.Html(Table(Row(12, "Accepted")) + NextLink(href));
        });

        var error = Assert.ThrowsAsync<RequestException>(
            () => client.GetSubmissionsAsync(Account, 0, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        AssertUnavailableReason("Invalid next-page link");
    }

    [Test]
    public void RejectsPaginationLoopBeforeFetchingThirdPage()
    {
        var calls = 0;
        var client = CreateClient(_ =>
        {
            calls++;
            Assert.That(calls, Is.LessThanOrEqualTo(2));
            return StubHttpMessageHandler.Html(
                Table(Row(13 - calls, "Accepted")) + NextLink("index.asp?main=status&amp;id_mem=7&amp;page=2"));
        });

        var error = Assert.ThrowsAsync<RequestException>(
            () => client.GetSubmissionsAsync(Account, 0, CancellationToken.None));

        Assert.That(error!.Error, Is.EqualTo(RequestError.ServiceUnavailable));
        Assert.That(calls, Is.EqualTo(2));
        AssertUnavailableReason("Pagination loop detected");
    }

    [TestCase("id_task=0")]
    [TestCase("id_task=abc")]
    [TestCase("id_problem=1&amp;id_task=42")]
    public async Task SkipsInvalidOrUnsupportedProblemIdentifiers(string query)
    {
        var invalid = Row(13, "Accepted").Replace("id_task=42", query, StringComparison.Ordinal);
        var client = CreateClient(_ => StubHttpMessageHandler.Html(Table(invalid + Row(12, "Accepted"))));

        var result = await client.GetSubmissionsAsync(Account, 0, CancellationToken.None).ConfigureAwait(false);

        Assert.That(result.Select(x => x.SubmissionId), Is.EqualTo(new[] { 12 }));
    }

    [Test]
    public async Task SkipsMissingProblemIdentifierAndContinuesReadingHistory()
    {
        var malformed = Row(13, "Accepted").Replace("id_task=42", "unused=1", StringComparison.Ordinal);
        var client = CreateClient(_ => StubHttpMessageHandler.Html(Table(malformed + Row(12, "Accepted"))));

        var result = await client.GetSubmissionsAsync(Account, 0, CancellationToken.None).ConfigureAwait(false);

        Assert.That(result.Select(x => x.SubmissionId), Is.EqualTo(new[] { 12 }));
        Assert.That(result.Single().ProblemId, Is.EqualTo(42));
    }

}
