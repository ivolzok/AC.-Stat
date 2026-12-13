using Backend.Application.Exceptions;
using Backend.Application.Groups.Commands.CreateInvitation;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class CreateInvitationHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);
    private readonly Mock<IGroupMemberRepository> _memberRepository = new(MockBehavior.Strict);
    private readonly Mock<IInvitationRepository> _invitationRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private CreateInvitationHandler CreateHandler() => new(
        _groupRepository.Object,
        _memberRepository.Object,
        _invitationRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsMissingGroup()
    {
        var request = new CreateInvitationCommand(11, 22, 3, " student ");

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsNonMember()
    {
        var request = new CreateInvitationCommand(11, 22, 3, " student ");

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync((UserToGroup?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsStudent()
    {
        var request = new CreateInvitationCommand(11, 22, 3, " student ");

        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Student));

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [TestCase(0)]
    public void HandleRejectsNonPositiveMaxUses(int maxUses)
    {
        var request = new CreateInvitationCommand(11, 22, maxUses, "student");

        ArrangeManagerAccess(request);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "maxUses");
    }

    [TestCase(" StUdEnT ", GroupRoleType.Student)]
    [TestCase(" MANAGER ", GroupRoleType.Manager)]
    public async Task HandleCreatesInvitationWithToken(string role, GroupRoleType expectedRole)
    {
        var request = new CreateInvitationCommand(11, 22, 3, role);

        ArrangeManagerAccess(request);
        Invitation? invitation = null;

        _invitationRepository.Setup(x => x.Add(It.IsAny<Invitation>(), Ct))
            .Callback<Invitation, CancellationToken>((item, _) => invitation = item);

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(invitation, Is.Not.Null);
        var savedInvitation = invitation!;
        Assert.That(savedInvitation.GroupId, Is.EqualTo(request.GroupId));
        Assert.That(savedInvitation.Role, Is.EqualTo(expectedRole));
        Assert.That(savedInvitation.MaxUses, Is.EqualTo(request.MaxUses));
        Assert.That(savedInvitation.UsesCount, Is.Zero);
        Assert.That(savedInvitation.Token, Does.Match("^[0-9a-f]{64}$"));

        _invitationRepository.Verify(x => x.Add(It.IsAny<Invitation>(), Ct), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [TestCase("owner")]
    public void HandleValidatesRole(string? role)
    {
        var request = new CreateInvitationCommand(11, 22, 3, role!);

        ArrangeManagerAccess(request);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "role");
    }

    private void ArrangeManagerAccess(CreateInvitationCommand request)
    {
        _groupRepository.Setup(x => x.ExistsAsync(request.GroupId, Ct)).ReturnsAsync(true);

        _memberRepository.Setup(x => x.GetAsync(request.UserId, request.GroupId, Ct))
            .ReturnsAsync(new UserToGroup(request.UserId, request.GroupId, GroupRoleType.Manager));
    }
}
