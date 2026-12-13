using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Pools.DTOs;
using Backend.Application.Pools.Queries.GetPools;
using Backend.Domain.Entities.Pools;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Pools.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetPoolsHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IPoolRepository> _poolRepository = new(MockBehavior.Strict);

    private GetPoolsHandler CreateHandler() => new(_userRepository.Object, _poolRepository.Object);

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new GetPoolsQuery(11);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Forbidden);

        Assert.That(exception.Message, Is.EqualTo("Недостаточно прав для доступа к пулам"));
    }

    [Test]
    public async Task HandleReturnsRepositoryResults()
    {
        var request = new GetPoolsQuery(11);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);
        IReadOnlyList<PoolDto> expected = [new(22, "Pool", "", ["dp"], 1)];

        _poolRepository.Setup(x => x.GetUserPoolsAsync(request.UserId, Ct)).ReturnsAsync(expected);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.SameAs(expected));
    }
}
