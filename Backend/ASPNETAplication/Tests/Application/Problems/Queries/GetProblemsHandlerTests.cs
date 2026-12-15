using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Problems.DTOs;
using Backend.Application.Problems.Queries.GetProblems;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Problems.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetProblemsHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IProblemRepository> _problemRepository = new(MockBehavior.Strict);

    private GetProblemsHandler CreateHandler() => new(_userRepository.Object, _problemRepository.Object);

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new GetProblemsQuery(11);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public async Task HandleReturnsRepositoryResults()
    {
        var request = new GetProblemsQuery(11);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);
        IReadOnlyList<SystemProblemDto> expected = [new(22, "Task", "https://example.com", "timus", 300, ["dp"])];

        _problemRepository.Setup(x => x.GetProblemsAsync(Ct)).ReturnsAsync(expected);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.SameAs(expected));
    }
}
