using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Users.DTOs;
using Backend.Application.Users.Queries.GetUser;
using Backend.Domain.Entities.Users;
using Backend.Domain.Enums;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Users.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetUserHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);

    private GetUserHandler CreateHandler() => new(_userRepository.Object);

    [Test]
    public void HandleRejectsMissingUser()
    {
        var request = new GetUserQuery(11);

        _userRepository.Setup(x => x.GetByIdAsync(request.UserId, Ct)).ReturnsAsync((User?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public async Task HandleMapsUserProfile()
    {
        var request = new GetUserQuery(11);
        var user = TestEntities.WithId(new User("person@example.com", "hash"), 11);
        user.ChangeName("Name");
        user.ChangeOrganization("Organization");
        user.ChangeStatus(UserStatusType.Teacher);

        _userRepository.Setup(x => x.GetByIdAsync(request.UserId, Ct)).ReturnsAsync(user);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.EqualTo(new UserDto(11, "Name", "Organization", "teacher")));
    }
}
