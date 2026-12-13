using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Problems.DTOs;
using Backend.Application.Problems.Queries.GetMyProblems;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Problems.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetMyProblemsHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IMyProblemRepository> _myProblemRepository = new(MockBehavior.Strict);

    private GetMyProblemsHandler CreateHandler() => new(_userRepository.Object, _myProblemRepository.Object);

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new GetMyProblemsQuery(11);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public async Task HandleReturnsRepositoryResults()
    {
        var request = new GetMyProblemsQuery(11);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);
        IReadOnlyList<MyProblemDto> expected = [new(22, new(33, "Task", "timus"), 300, ["dp"])];

        _myProblemRepository.Setup(x => x.GetMyProblemsAsync(request.UserId, Ct)).ReturnsAsync(expected);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.SameAs(expected));
    }
}
