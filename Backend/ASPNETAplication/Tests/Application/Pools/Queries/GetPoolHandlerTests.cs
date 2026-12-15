using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Pools.DTOs;
using Backend.Application.Pools.Queries.GetPool;
using Backend.Domain.Entities.Pools;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Pools.Queries;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class GetPoolHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IPoolRepository> _poolRepository = new(MockBehavior.Strict);

    private GetPoolHandler CreateHandler() => new(_userRepository.Object, _poolRepository.Object);

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new GetPoolQuery(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Forbidden);

        Assert.That(exception.Message, Is.EqualTo("Недостаточно прав для доступа к пулам"));
    }

    [Test]
    public void HandleRejectsMissingEntity()
    {
        var request = new GetPoolQuery(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        _poolRepository.Setup(x => x.GetPoolDetailsAsync(request.UserId, request.PoolId, Ct))
            .ReturnsAsync((PoolDetailsDto?)null);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.NotFound);

        Assert.That(exception.Message, Is.EqualTo("Пул не найден в ваших пулах"));
    }

    [Test]
    public async Task HandleReturnsRequestedDetails()
    {
        var request = new GetPoolQuery(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var expected = new PoolDetailsDto(22, "Pool", "", ["dp"], []);

        _poolRepository.Setup(x => x.GetPoolDetailsAsync(request.UserId, request.PoolId, Ct))
            .ReturnsAsync(expected);

        var result = await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.SameAs(expected));
    }
}
