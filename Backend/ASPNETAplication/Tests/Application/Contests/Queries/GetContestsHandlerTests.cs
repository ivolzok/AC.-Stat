using Backend.Application.Contests.DTOs;
using Backend.Application.Contests.Queries.GetContests;
using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Contests;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Contests.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetContestsHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IContestRepository> _contestRepository = new(MockBehavior.Strict);

    private GetContestsHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _contestRepository.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new GetContestsQuery(11, 22);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsNonMember()
    {
        var request = new GetContestsQuery(11, 22);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.ExistsAsync(request.UserId, request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public async Task HandleReturnsGroupContests()
    {
        var request = new GetContestsQuery(11, 22);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.ExistsAsync(request.UserId, request.GroupId, Ct)).ReturnsAsync(true);
        IReadOnlyList<ContestDto> expected = [new(33, "Contest", "", 2, TestEntities.Start, TestEntities.End)];

        _contestRepository.Setup(x => x.GetGroupContestsAsync(request.GroupId, Ct)).ReturnsAsync(expected);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.SameAs(expected));
    }
}
