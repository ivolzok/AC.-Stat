using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Parsers;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Services;
using Backend.Application.Problems.Commands.CreateProblem;
using Backend.Application.Services;
using Backend.Application.ServicesDTOs;
using Backend.Domain.Entities.Problems;
using Backend.Domain.Enums;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Problems.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class CreateProblemHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IProblemRepository> _problemRepository = new(MockBehavior.Strict);
    private readonly Mock<IMyProblemRepository> _myProblemRepository = new(MockBehavior.Strict);
    private readonly Mock<ITagRepository> _tagRepository = new(MockBehavior.Strict);
    private readonly Mock<ITagToProblemRepository> _tagToProblemRepository = new(MockBehavior.Strict);
    private readonly Mock<ITagToMyProblemRepository> _tagToMyProblemRepository = new(MockBehavior.Strict);
    private readonly Mock<IProblemLinkService> _problemLinkService = new(MockBehavior.Strict);
    private readonly Mock<IProblemRateService> _problemRateService = new(MockBehavior.Strict);
    private readonly Mock<IProblemStatementParserFactory> _parserFactory = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private CreateProblemHandler CreateHandler() => new(
        _userRepository.Object,
        _problemRepository.Object,
        _myProblemRepository.Object,
        _tagRepository.Object,
        _tagToProblemRepository.Object,
        _tagToMyProblemRepository.Object,
        _problemLinkService.Object,
        _problemRateService.Object,
        _parserFactory.Object,
        _unitOfWork.Object,
        NullLogger<CreateProblemHandler>.Instance);

    private Mock<IProblemStatementParser> ArrangeNewProblem(CreateProblemCommand request)
    {
        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var platform = PlatformType.Timus;
        var platformProblemId = 42;
        var link = request.Link.Trim();

        _problemLinkService.Setup(x => x.TryParse(link, out platform, out platformProblemId))
            .Returns(true);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, Ct)).ReturnsAsync(true);

        _problemRepository.Setup(x => x.GetByPlatformIdAsync(platform, platformProblemId, Ct))
            .ReturnsAsync((Problem?)null);

        var parser = new Mock<IProblemStatementParser>(MockBehavior.Strict);

        _parserFactory.Setup(x => x.GetParser(platform)).Returns(parser.Object);
        return parser;
    }

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new CreateProblemCommand(11, " https://acm.timus.ru/problem.aspx?num=42 ", [1, 2], 500);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsUnsupportedLink()
    {
        var request = new CreateProblemCommand(11, " https://example.com/task ", [1, 2], 500);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var platform = PlatformType.Timus;
        var platformProblemId = 42;

        _problemLinkService.Setup(x => x.TryParse(
            "https://example.com/task",
            out platform,
            out platformProblemId))
            .Returns(false);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "link");
    }

    [Test]
    public void HandleRejectsUnknownTags()
    {
        var request = new CreateProblemCommand(11, " https://acm.timus.ru/problem.aspx?num=42 ", [1, 2], 500);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var platform = PlatformType.Timus;
        var platformProblemId = 42;

        _problemLinkService.Setup(
            x => x.TryParse("https://acm.timus.ru/problem.aspx?num=42", out platform, out platformProblemId))
            .Returns(true);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "tagsId");
    }

    [Test]
    public void HandleRejectsProblemAlreadyInArchive()
    {
        var request = new CreateProblemCommand(11, " https://acm.timus.ru/problem.aspx?num=42 ", [1, 2], 500);

        var problem = ArrangeExistingSystemProblem(request);

        _myProblemRepository.Setup(x => x.ExistsAsync(request.UserId, problem.Id, Ct)).ReturnsAsync(true);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Conflict);
    }

    [Test]
    public async Task HandleForksExistingProblemWithoutParsing()
    {
        var request = new CreateProblemCommand(11, " https://acm.timus.ru/problem.aspx?num=42 ", [1, 2], 500);

        var problem = ArrangeExistingSystemProblem(request);

        _myProblemRepository.Setup(x => x.ExistsAsync(request.UserId, problem.Id, Ct)).ReturnsAsync(false);
        MyProblem? myProblem = null;
        var myTags = new List<TagToMyProblem>();

        ArrangeArchiveCreation(item => myProblem = item, myTags);

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct))
            .Callback(() =>
            {
                Assert.That(myProblem, Is.Not.Null);
                Assert.That(myTags, Has.Count.EqualTo(request.TagsId.Count));
            })
            .ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        AssertCreatedArchiveProblem(request, problem, myProblem, myTags);

        _myProblemRepository.Verify(x => x.Add(It.IsAny<MyProblem>(), Ct), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [TestCase("http")]
    [TestCase("httpStatus")]
    [TestCase("io")]
    [TestCase("timeout")]
    public void HandleMapsExpectedParserFailuresToServiceUnavailable(string failure)
    {
        var request = new CreateProblemCommand(11, " https://acm.timus.ru/problem.aspx?num=42 ", [1, 2], 500);
        var parser = ArrangeNewProblem(request);
        Exception exception = failure switch
        {
            "http" => new HttpRequestException("Unavailable"),
            "httpStatus" => new HttpRequestException(
                "Unavailable",
                null,
                System.Net.HttpStatusCode.ServiceUnavailable),
            "io" => new IOException("Unavailable"),
            "timeout" => new OperationCanceledException("Client timeout"),
            _ => throw new ArgumentOutOfRangeException(nameof(failure))
        };

        parser.Setup(x => x.Parse("https://acm.timus.ru/problem.aspx?num=42", Ct)).ThrowsAsync(exception);

        var error = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.ServiceUnavailable);

        Assert.That(error.Title, Is.EqualTo("Не удалось загрузить задачу"));
    }

    [TestCase("null")]
    [TestCase("id")]
    [TestCase("name")]
    [TestCase("url")]
    [TestCase("statement")]
    [TestCase("missingExamples")]
    [TestCase("example")]
    [TestCase("longName")]
    [TestCase("longUrl")]
    public void HandleRejectsInvalidParsedProblem(string failure)
    {
        var request = new CreateProblemCommand(11, " https://acm.timus.ru/problem.aspx?num=42 ", [1, 2], 500);
        var parser = ArrangeNewProblem(request);
        var parsed = CreateInvalidParsedProblem(failure);

        parser.Setup(x => x.Parse("https://acm.timus.ru/problem.aspx?num=42", Ct)).ReturnsAsync(parsed);

        var error = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.ServiceUnavailable);

        Assert.That(error.Title, Is.EqualTo("Не удалось загрузить задачу"));
    }

    [Test]
    public void HandlePropagatesCallerCancellation()
    {
        var request = new CreateProblemCommand(11, "https://acm.timus.ru/problem.aspx?num=42", [1], 500);
        var ct = new CancellationToken(canceled: true);
        var platform = PlatformType.Timus;
        var platformProblemId = 42;

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, ct)).ReturnsAsync(true);

        _problemLinkService.Setup(x => x.TryParse(request.Link, out platform, out platformProblemId))
            .Returns(true);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, ct)).ReturnsAsync(true);

        _problemRepository.Setup(x => x.GetByPlatformIdAsync(platform, platformProblemId, ct))
            .ReturnsAsync((Problem?)null);

        var parser = new Mock<IProblemStatementParser>(MockBehavior.Strict);

        _parserFactory.Setup(x => x.GetParser(platform)).Returns(parser.Object);

        parser.Setup(x => x.Parse(request.Link, ct)).Returns(Task.FromCanceled<ProblemDto>(ct));

        Assert.CatchAsync<OperationCanceledException>(() => CreateHandler().Handle(request, ct));
    }

    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task HandleCreatesSystemProblemAndArchiveWithSeparateRates(bool maxName, bool maxLink)
    {
        const string prefix = "https://acm.timus.ru/problem.aspx?num=";
        var link = maxLink ? prefix + new string('0', Problem.MaxLinkLength - prefix.Length - 2) + "42" : prefix + "42";
        var name = maxName ? new string('n', Problem.MaxNameLength) : "Task";
        var request = new CreateProblemCommand(11, $" {link} ", [1, 2], 500);
        var parser = ArrangeNewProblem(request);
        var statement = CreateStatement();

        parser.Setup(x => x.Parse(link, Ct))
            .ReturnsAsync(new ProblemDto(42, name, statement, 5, link));

        _problemRateService.Setup(x => x.CalculateRate(PlatformType.Timus, 5)).Returns(200);
        Problem? problem = null;
        var systemTags = new List<TagToProblem>();

        ArrangeSystemProblemCreation(item => problem = item, systemTags);
        MyProblem? myProblem = null;
        var myTags = new List<TagToMyProblem>();

        ArrangeArchiveCreation(item => myProblem = item, myTags);

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct))
            .Callback(() =>
            {
                Assert.That(problem, Is.Not.Null);
                Assert.That(myProblem, Is.Not.Null);
                Assert.That(systemTags, Has.Count.EqualTo(request.TagsId.Count));
                Assert.That(myTags, Has.Count.EqualTo(request.TagsId.Count));
            })
            .ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        AssertCreatedSystemProblem(problem, name, link, statement, systemTags, request.TagsId);
        AssertCreatedArchiveProblem(request, problem, myProblem, myTags);

        _problemRepository.Verify(x => x.Add(It.IsAny<Problem>(), Ct), Times.Once);
        _myProblemRepository.Verify(x => x.Add(It.IsAny<MyProblem>(), Ct), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [Test]
    public void HandleRequiresTagsBeforeCreatingProblem()
    {
        var request = new CreateProblemCommand(11, "https://acm.timus.ru/problem.aspx?num=42", [], 500);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "tagsId");
    }

    [TestCase(null)]
    public void HandleRejectsMissingLink(string? link)
    {
        var request = new CreateProblemCommand(11, link!, [1], 500);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "link");
    }

    [Test]
    public void HandleRejectsInvalidRateBeforeAccessingProblem()
    {
        var request = new CreateProblemCommand(11, "https://acm.timus.ru/problem.aspx?num=42", [1], -1);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "rate");
    }

    private static void AssertCreatedSystemProblem(
        Problem? problem,
        string name,
        string link,
        ProblemStatement statement,
        IReadOnlyList<TagToProblem> systemTags,
        IReadOnlyList<int> tagsId)
    {
        Assert.That(problem, Is.Not.Null);
        var savedProblem = problem!;
        Assert.That(savedProblem.PlatformProblemId, Is.EqualTo(42));
        Assert.That(savedProblem.Platform, Is.EqualTo(PlatformType.Timus));
        Assert.That(savedProblem.Name, Is.EqualTo(name));
        Assert.That(savedProblem.Link, Is.EqualTo(link));
        Assert.That(savedProblem.Rate, Is.EqualTo(200));
        Assert.That(savedProblem.Statement, Is.EqualTo(ProblemStatementSerializer.Serialize(statement)));
        Assert.That(systemTags.Select(x => x.TagId), Is.EquivalentTo(tagsId));
        Assert.That(systemTags.All(x => ReferenceEquals(x.Problem, problem)), Is.True);
    }

    private static ProblemDto CreateInvalidParsedProblem(string failure)
    {
        var statement = CreateStatement();
        var parsed = new ProblemDto(42, "Task", statement, 5, "https://acm.timus.ru/problem.aspx?num=42");
        return failure switch
        {
            "null" => null!,
            "id" => parsed with { Id = 43 },
            "name" => parsed with { Name = " " },
            "url" => parsed with { Url = "https://acm.timus.ru/problem.aspx?num=43" },
            "statement" => parsed with { Statement = statement with { Statement = " " } },
            "missingStatement" => parsed with { Statement = null! },
            "missingField" => parsed with { Statement = statement with { Input = null! } },
            "missingExamples" => parsed with { Statement = statement with { Examples = null! } },
            "example" => parsed with { Statement = statement with { Examples = [new(null!, "2")] } },
            "mixedExamples" => parsed with
            {
                Statement = statement with { Examples = [new("1", "2"), new("3", null!)] }
            },
            "longName" => parsed with { Name = new string('n', Problem.MaxNameLength + 1) },
            "longUrl" => parsed with { Url = new string('u', Problem.MaxLinkLength + 1) },
            _ => throw new ArgumentOutOfRangeException(nameof(failure))
        };
    }

    private static void AssertCreatedArchiveProblem(
        CreateProblemCommand request,
        Problem? problem,
        MyProblem? myProblem,
        List<TagToMyProblem> myTags)
    {
        Assert.That(myProblem, Is.Not.Null);
        var savedMyProblem = myProblem!;
        Assert.That(savedMyProblem.UserId, Is.EqualTo(request.UserId));
        Assert.That(savedMyProblem.Rate, Is.EqualTo(request.Rate));
        Assert.That(savedMyProblem.Problem, Is.SameAs(problem));
        Assert.That(myTags.Select(x => x.TagId), Is.EquivalentTo(request.TagsId));
        Assert.That(myTags.All(x => ReferenceEquals(x.MyProblem, myProblem)), Is.True);
    }

    private Problem ArrangeExistingSystemProblem(CreateProblemCommand request)
    {
        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var platform = PlatformType.Timus;
        var platformProblemId = 42;

        _problemLinkService.Setup(
            x => x.TryParse("https://acm.timus.ru/problem.aspx?num=42", out platform, out platformProblemId))
            .Returns(true);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, Ct)).ReturnsAsync(true);

        var problem = TestEntities.WithId(
            new Problem(42, platform, "Task", "https://acm.timus.ru/problem.aspx?num=42", "Statement", 200),
            33);

        _problemRepository.Setup(x => x.GetByPlatformIdAsync(platform, platformProblemId, Ct))
            .ReturnsAsync(problem);

        return problem;
    }

    private void ArrangeArchiveCreation(Action<MyProblem> capture, List<TagToMyProblem> myTags)
    {
        _myProblemRepository.Setup(x => x.Add(It.IsAny<MyProblem>(), Ct))
            .Callback<MyProblem, CancellationToken>((item, _) => capture(item));

        _tagToMyProblemRepository.Setup(x => x.Add(It.IsAny<TagToMyProblem>(), Ct))
            .Callback<TagToMyProblem, CancellationToken>((item, _) => myTags.Add(item));
    }

    private static ProblemStatement CreateStatement() => new(
        "1 s",
        "64 MB",
        "Statement",
        "Input",
        "Output",
        [new("1", "2")],
        "",
        "");

    private void ArrangeSystemProblemCreation(Action<Problem> capture, List<TagToProblem> systemTags)
    {
        _problemRepository.Setup(x => x.Add(It.IsAny<Problem>(), Ct))
            .Callback<Problem, CancellationToken>((item, _) => capture(item));

        _tagToProblemRepository.Setup(x => x.Add(It.IsAny<TagToProblem>(), Ct))
            .Callback<TagToProblem, CancellationToken>((item, _) => systemTags.Add(item));
    }
}
