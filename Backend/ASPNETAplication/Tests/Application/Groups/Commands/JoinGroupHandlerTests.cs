using Backend.Application.Exceptions;
using Backend.Application.Groups.Commands.JoinGroup;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Application.Interfaces.Services;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class JoinGroupHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IInvitationRepository> _invitationRepository = new(MockBehavior.Strict);
    private readonly Mock<IInvitationLinkService> _linkService = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private JoinGroupHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _invitationRepository.Object,
        _linkService.Object,
        _unitOfWork.Object);

    [TestCase(" link ")]
    public void HandleRejectsInvalidLink(string? link)
    {
        var request = new JoinGroupCommand(11, link!);
        var token = string.Empty;
        var normalizedLink = link is null ? null : "link";

        _linkService.Setup(x => x.TryGetToken(normalizedLink, out token)).Returns(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Validation);
    }

    [Test]
    public void HandleRejectsMissingInvitation()
    {
        var request = new JoinGroupCommand(11, " link ");
        var token = "token";

        _linkService.Setup(x => x.TryGetToken("link", out token)).Returns(true);

        _invitationRepository.Setup(x => x.GetByTokenAsync(token, Ct)).ReturnsAsync((Invitation?)null);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.NotFound);

        Assert.That(exception.Message, Is.EqualTo("Инвайт-ссылка не найдена"));
    }

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new JoinGroupCommand(11, " link ");
        var token = "token";

        _linkService.Setup(x => x.TryGetToken("link", out token)).Returns(true);

        var invitation = new Invitation(22, token, GroupRoleType.Student, 1);

        _invitationRepository.Setup(x => x.GetByTokenAsync(token, Ct)).ReturnsAsync(invitation);

        _groupRepository.Setup(x => x.ExistsAsync(invitation.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsExistingMembership()
    {
        var request = new JoinGroupCommand(11, " link ");
        var token = "token";

        _linkService.Setup(x => x.TryGetToken("link", out token)).Returns(true);

        var invitation = new Invitation(22, token, GroupRoleType.Student, 1);

        _invitationRepository.Setup(x => x.GetByTokenAsync(token, Ct)).ReturnsAsync(invitation);

        _groupRepository.Setup(x => x.ExistsAsync(invitation.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.ExistsAsync(request.UserId, invitation.GroupId, Ct))
            .ReturnsAsync(true);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Conflict);
    }

    [Test]
    public void HandleRejectsExhaustedInvitation()
    {
        var request = new JoinGroupCommand(11, " link ");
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
        _unitOfWork.VerifyNoOtherCalls();
    }

    [TestCase(2, 1, GroupRoleType.Manager, true)]
    [TestCase(2, 0, GroupRoleType.Student, false)]
    public async Task HandleAddsMemberAndConsumesInvitation(
        int maxUses,
        int usedBefore,
        GroupRoleType role,
        bool exhausted)
    {
        var request = new JoinGroupCommand(11, " link ");
        var token = "token";

        _linkService.Setup(x => x.TryGetToken("link", out token)).Returns(true);

        var invitation = new Invitation(22, token, role, maxUses);
        for (var i = 0; i < usedBefore; i++)
            invitation.IncrementUses();

        _invitationRepository.Setup(x => x.GetByTokenAsync(token, Ct)).ReturnsAsync(invitation);

        _groupRepository.Setup(x => x.ExistsAsync(invitation.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.ExistsAsync(request.UserId, invitation.GroupId, Ct))
            .ReturnsAsync(false);
        UserToGroup? member = null;

        _memberRepository.Setup(x => x.Add(It.IsAny<UserToGroup>(), Ct))
            .Callback<UserToGroup, CancellationToken>((item, _) => member = item);
        if (exhausted)
        {
            _invitationRepository.Setup(x => x.Remove(invitation)).Callback(() =>
            {
                Assert.That(member, Is.Not.Null);
                Assert.That(invitation.UsesCount, Is.EqualTo(usedBefore + 1));
                Assert.That(invitation.IsActive(), Is.False);
            });
        }
        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct))
            .Callback(() =>
            {
                Assert.That(member, Is.Not.Null);
                Assert.That(invitation.UsesCount, Is.EqualTo(usedBefore + 1));

                _invitationRepository.Verify(
                    x => x.Remove(invitation),
                    exhausted ? Times.Once() : Times.Never());
            })
            .ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(member, Is.Not.Null);
        var savedMember = member!;
        Assert.That(savedMember.UserId, Is.EqualTo(request.UserId));
        Assert.That(savedMember.GroupId, Is.EqualTo(invitation.GroupId));
        Assert.That(savedMember.Role, Is.EqualTo(invitation.Role));
        Assert.That(invitation.UsesCount, Is.EqualTo(usedBefore + 1));
        Assert.That(invitation.IsActive(), Is.EqualTo(!exhausted));

        _invitationRepository.Verify(x => x.Remove(invitation), exhausted ? Times.Once() : Times.Never());
        _memberRepository.Verify(x => x.Add(It.IsAny<UserToGroup>(), Ct), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }
}
