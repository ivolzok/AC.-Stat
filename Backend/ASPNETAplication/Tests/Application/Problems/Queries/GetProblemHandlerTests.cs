using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Problems.DTOs;
using Backend.Application.Problems.Queries.GetProblem;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Problems.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetProblemHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IProblemRepository> _problemRepository = new(MockBehavior.Strict);

    private GetProblemHandler CreateHandler() => new(_userRepository.Object, _problemRepository.Object);

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new GetProblemQuery(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsMissingEntity()
    {
        var request = new GetProblemQuery(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        _problemRepository.Setup(x => x.GetProblemDetailsAsync(request.UserId, request.ProblemId, Ct))
            .ReturnsAsync((SystemProblemDetailsDto?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public async Task HandleReturnsRequestedDetails()
    {
        var request = new GetProblemQuery(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var expected = new SystemProblemDetailsDto(
            22,
            "Task",
            "https://example.com",
            "timus",
            200,
            ["dp"],
            "Statement",
            true);

        _problemRepository.Setup(x => x.GetProblemDetailsAsync(request.UserId, request.ProblemId, Ct))
            .ReturnsAsync(expected);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.SameAs(expected));
    }
}
