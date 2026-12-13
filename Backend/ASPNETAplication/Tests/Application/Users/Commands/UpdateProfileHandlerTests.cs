using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Users.Commands.UpdateProfile;
using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Users.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UpdateProfileHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private UpdateProfileHandler CreateHandler() => new(_userRepository.Object, _unitOfWork.Object);

    [Test]
    public void HandleRejectsMissingUser()
    {
        var request = new UpdateProfileCommand(11, " Name ", " Organization ", " TEACHER ");

        _userRepository.Setup(x => x.GetByIdAsync(request.CurrentUserId, Ct)).ReturnsAsync((User?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Unauthorized);
    }

    [Test]
    public async Task HandleUpdatesProfileAndSaves()
    {
        var request = new UpdateProfileCommand(11, " Name ", " Organization ", " TEACHER ");
        var user = new User("person@example.com", "hash");

        _userRepository.Setup(x => x.GetByIdAsync(request.CurrentUserId, Ct)).ReturnsAsync(user);

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(user.Name, Is.EqualTo("Name"));
        Assert.That(user.Organization, Is.EqualTo("Organization"));
        Assert.That(user.Status, Is.EqualTo(UserStatusType.Teacher));

        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

}
