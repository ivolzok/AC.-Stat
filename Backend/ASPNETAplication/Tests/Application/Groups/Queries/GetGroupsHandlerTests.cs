using Backend.Application.Groups.DTOs;
using Backend.Application.Groups.Queries.GetGroups;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Domain.Entities.Groups;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Groups.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetGroupsHandlerTests : HandlerTestBase
{
    private readonly Mock<IGroupRepository> _groupRepository = new(MockBehavior.Strict);

    private GetGroupsHandler CreateHandler() => new(_groupRepository.Object);

    [Test]
    public async Task HandleReturnsOnlyRequestedUserGroups()
    {
        var request = new GetGroupsQuery(11);
        IReadOnlyList<GroupDto> expected = [new(22, "Group", "", "manager", 5)];

        _groupRepository.Setup(x => x.GetUserGroupsAsync(request.UserId, Ct)).ReturnsAsync(expected);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.SameAs(expected));
    }
}
