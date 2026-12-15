using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Pools.Commands.DeletePool;
using Backend.Domain.Entities.Pools;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Pools.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class DeletePoolHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IPoolRepository> _poolRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private DeletePoolHandler CreateHandler() => new(
        _userRepository.Object,
        _poolRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new DeletePoolCommand(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Forbidden);

        Assert.That(exception.Message, Is.EqualTo("Недостаточно прав для доступа к пулам"));
    }

    [Test]
    public void HandleRejectsMissingEntity()
    {
        var request = new DeletePoolCommand(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        _poolRepository.Setup(x => x.GetByIdAsync(request.UserId, request.PoolId, Ct))
            .ReturnsAsync((Pool?)null);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.NotFound);

        Assert.That(exception.Message, Is.EqualTo("Пул не найден в ваших пулах"));
    }

    [Test]
    public async Task HandleRemovesEntityAndSaves()
    {
        var request = new DeletePoolCommand(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var entity = new Pool(11, "Pool", "");

        _poolRepository.Setup(x => x.GetByIdAsync(request.UserId, request.PoolId, Ct)).ReturnsAsync(entity);

        _poolRepository.Setup(x => x.Remove(entity));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        _poolRepository.Verify(x => x.Remove(entity), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }
}
