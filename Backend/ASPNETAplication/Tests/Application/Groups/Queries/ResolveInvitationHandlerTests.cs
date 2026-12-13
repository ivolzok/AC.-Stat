using Backend.Application.Exceptions;
using Backend.Application.Groups.DTOs;
using Backend.Application.Groups.Queries.ResolveInvitation;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Application.Interfaces.Services;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ResolveInvitationHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IInvitationRepository> _invitationRepository = new(MockBehavior.Strict);
    private readonly Mock<IInvitationLinkService> _linkService = new(MockBehavior.Strict);

    private ResolveInvitationHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _invitationRepository.Object,
        _linkService.Object);

    [TestCase(" link ")]
    public void HandleRejectsInvalidLink(string? link)
    {
        var request = new ResolveInvitationQuery(link!);
        var token = string.Empty;
        var normalizedLink = link is null ? null : "link";

        _linkService.Setup(x => x.TryGetToken(normalizedLink, out token)).Returns(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Validation);
    }

    [Test]
    public void HandleRejectsMissingInvitation()
    {
        var request = new ResolveInvitationQuery(" link ");
        var token = "token";

        _linkService.Setup(x => x.TryGetToken("link", out token)).Returns(true);

        _invitationRepository.Setup(x => x.GetByTokenAsync(token, Ct)).ReturnsAsync((Invitation?)null);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.NotFound);

        Assert.That(exception.Message, Is.EqualTo("Инвайт-ссылка не найдена"));
    }

    [Test]
    public void HandleRejectsExhaustedInvitation()
    {
        var request = new ResolveInvitationQuery(" link ");
        var token = "token";

        _linkService.Setup(x => x.TryGetToken("link", out token)).Returns(true);

        var invitation = new Invitation(22, token, GroupRoleType.Student, 1);

        _invitationRepository.Setup(x => x.GetByTokenAsync(token, Ct)).ReturnsAsync(invitation);
        invitation.IncrementUses();

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.NotFound);

        Assert.That(exception.Message, Is.EqualTo("Инвайт-ссылка не найдена"));
        Assert.That(invitation.UsesCount, Is.EqualTo(1));

        _groupRepository.VerifyNoOtherCalls();
        _memberRepository.VerifyNoOtherCalls();
        _invitationRepository.Verify(x => x.Remove(It.IsAny<Invitation>()), Times.Never);
    }

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new ResolveInvitationQuery(" link ");
        var token = "token";

        _linkService.Setup(x => x.TryGetToken("link", out token)).Returns(true);

        var invitation = new Invitation(22, token, GroupRoleType.Student, 1);

        _invitationRepository.Setup(x => x.GetByTokenAsync(token, Ct)).ReturnsAsync(invitation);

        _groupRepository.Setup(x => x.GetByIdAsync(invitation.GroupId, Ct)).ReturnsAsync((Group?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public async Task HandleReturnsGroupAndRoleWithoutConsumingInvite()
    {
        var request = new ResolveInvitationQuery(" link ");
        var token = "token";

        _linkService.Setup(x => x.TryGetToken("link", out token)).Returns(true);

        var invitation = new Invitation(22, token, GroupRoleType.Student, 1);

        _invitationRepository.Setup(x => x.GetByTokenAsync(token, Ct)).ReturnsAsync(invitation);

        var group = TestEntities.WithId(new Group("Group", "Description"), invitation.GroupId);

        _groupRepository.Setup(x => x.GetByIdAsync(invitation.GroupId, Ct)).ReturnsAsync(group);

        _memberRepository.Setup(x => x.CountByGroupIdAsync(group.Id, Ct)).ReturnsAsync(5);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result.Role, Is.EqualTo("student"));
        Assert.That(result.Group, Is.EqualTo(new InvitationGroupDto(22, "Group", "Description", 5)));
        Assert.That(invitation.UsesCount, Is.Zero);
    }
}
