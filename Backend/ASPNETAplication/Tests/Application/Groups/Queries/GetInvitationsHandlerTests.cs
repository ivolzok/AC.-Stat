using Backend.Application.Exceptions;
using Backend.Application.Groups.DTOs;
using Backend.Application.Groups.Queries.GetInvitations;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Application.Interfaces.Services;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetInvitationsHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IInvitationRepository> _invitationRepository = new(MockBehavior.Strict);
    private readonly Mock<IInvitationLinkService> _linkService = new(MockBehavior.Strict);

    private GetInvitationsHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _invitationRepository.Object,
        _linkService.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new GetInvitationsQuery(11, 22);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsStudent()
    {
        var request = new GetInvitationsQuery(11, 22);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Student));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public async Task HandleMapsInvitationsAndBuildsLinks()
    {
        var request = new GetInvitationsQuery(11, 22);

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Manager));

        var invitation = TestEntities.WithId(new Invitation(22, "token", GroupRoleType.Student, 3), 33);

        _invitationRepository.Setup(x => x.GetActiveByGroupIdAsync(request.GroupId, Ct))
            .ReturnsAsync(new[] { invitation });

        _linkService.Setup(x => x.BuildLink(invitation.Token)).Returns("https://example.com/invite/token");

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(
            result,
            Is.EqualTo(new[] { new InvitationDto(33, "https://example.com/invite/token", 3, "student") }));
    }
}
