using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Problems.DTOs;
using Backend.Application.Problems.Queries.GetMyProblem;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Problems.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetMyProblemHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IMyProblemRepository> _myProblemRepository = new(MockBehavior.Strict);

    private GetMyProblemHandler CreateHandler() => new(_userRepository.Object, _myProblemRepository.Object);

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new GetMyProblemQuery(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsMissingEntity()
    {
        var request = new GetMyProblemQuery(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        _myProblemRepository.Setup(x => x.GetMyProblemDetailsAsync(request.UserId, request.MyProblemId, Ct))
            .ReturnsAsync((MyProblemDetailsDto?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public async Task HandleReturnsRequestedDetails()
    {
        var request = new GetMyProblemQuery(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var expected = new MyProblemDetailsDto(
            22,
            new(33, "Task", "https://example.com", "timus", 200, ["dp"]),
            250,
            ["graphs"]);

        _myProblemRepository.Setup(x => x.GetMyProblemDetailsAsync(request.UserId, request.MyProblemId, Ct))
            .ReturnsAsync(expected);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.SameAs(expected));
    }
}
