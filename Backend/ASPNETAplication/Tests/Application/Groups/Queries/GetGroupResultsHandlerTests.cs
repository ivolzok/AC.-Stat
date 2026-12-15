using Backend.Application.Exceptions;
using Backend.Application.Groups.DTOs;
using Backend.Application.Groups.Queries.GetGroupResults;
using Backend.Application.Interfaces.Repositories.Groups;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetGroupResultsHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);

    private GetGroupResultsHandler CreateHandler() => new(_groupRepository.Object, _memberRepository.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new GetGroupResultsQuery(11, 22);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsNonMember()
    {
        var request = new GetGroupResultsQuery(11, 22);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.ExistsAsync(request.UserId, request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public async Task HandleReturnsGroupResultsUsingUtc()
    {
        var request = new GetGroupResultsQuery(11, 22);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.ExistsAsync(request.UserId, request.GroupId, Ct)).ReturnsAsync(true);

        var expected = new GroupResultsDto(new(0, 0, 0), [], []);

        _groupRepository.Setup(
            x => x.GetGroupResultsAsync(
                request.GroupId,
                It.Is<DateTime>(date => date.Kind == DateTimeKind.Utc),
                Ct))
            .ReturnsAsync(expected);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.SameAs(expected));
    }
}
