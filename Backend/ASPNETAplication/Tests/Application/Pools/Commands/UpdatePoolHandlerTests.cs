using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Pools.Commands.UpdatePool;
using Backend.Domain.Entities.Pools;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Pools.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UpdatePoolHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IPoolRepository> _poolRepository = new(MockBehavior.Strict);
    private readonly Mock<IMyProblemRepository> _myProblemRepository = new(MockBehavior.Strict);
    private readonly Mock<ITagRepository> _tagRepository = new(MockBehavior.Strict);
    private readonly Mock<IMyProblemToPoolRepository> _myProblemToPoolRepository = new(MockBehavior.Strict);
    private readonly Mock<ITagToPoolRepository> _tagToPoolRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private UpdatePoolHandler CreateHandler() => new(
        _userRepository.Object,
        _poolRepository.Object,
        _myProblemRepository.Object,
        _tagRepository.Object,
        _myProblemToPoolRepository.Object,
        _tagToPoolRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new UpdatePoolCommand(11, 22, " Pool ", " Description ", [2, 3], [32, 33, 31]);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Forbidden);

        Assert.That(exception.Message, Is.EqualTo("Недостаточно прав для доступа к пулам"));
    }

    [Test]
    public void HandleRejectsMissingPool()
    {
        var request = new UpdatePoolCommand(11, 22, " Pool ", " Description ", [2, 3], [32, 33, 31]);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        _poolRepository.Setup(x => x.GetByIdAsync(request.UserId, request.PoolId, Ct))
            .ReturnsAsync((Pool?)null);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.NotFound);

        Assert.That(exception.Message, Is.EqualTo("Пул не найден в ваших пулах"));
    }

    [Test]
    public void HandleRejectsDuplicateName()
    {
        var request = new UpdatePoolCommand(11, 22, " Pool ", " Description ", [2, 3], [32, 33, 31]);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var pool = TestEntities.WithId(new Pool(11, "Old", ""), 22);

        _poolRepository.Setup(x => x.GetByIdAsync(request.UserId, request.PoolId, Ct)).ReturnsAsync(pool);

        _poolRepository.Setup(x => x.ExistsByNameAsync(request.UserId, "Pool", pool.Id, Ct))
            .ReturnsAsync(true);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Conflict);
    }

    [Test]
    public void HandleRejectsUnknownTags()
    {
        var request = new UpdatePoolCommand(11, 22, " Pool ", " Description ", [2, 3], [32, 33, 31]);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var pool = TestEntities.WithId(new Pool(11, "Old", ""), 22);

        ArrangeExistingPoolWithAvailableName(request, pool);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "tagsId");
    }

    [Test]
    public void HandleRejectsProblemsOutsideUserArchive()
    {
        var request = new UpdatePoolCommand(11, 22, " Pool ", " Description ", [2, 3], [32, 33, 31]);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var pool = TestEntities.WithId(new Pool(11, "Old", ""), 22);

        ArrangeExistingPoolWithAvailableName(request, pool);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, Ct)).ReturnsAsync(true);

        _myProblemRepository.Setup(x => x.AllMyProblemsExistAsync(request.UserId, request.MyProblemsId, Ct))
            .ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public async Task HandleUpdatesOnlyDifferencesAndReordersProblems()
    {
        var request = new UpdatePoolCommand(11, 22, " Pool ", " Description ", [2, 3], [32, 33, 31]);

        var pool = ArrangeEditablePool(request);

        var removedTag = ArrangeTagChanges(pool);
        var (first, second, removed) = ArrangeProblemChanges(pool);

        _poolRepository.Setup(x => x.MarkUpdated(pool));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct))
            .Callback(() =>
            {
                Assert.That(first.Position, Is.EqualTo(2));
                Assert.That(second.Position, Is.Zero);

                _poolRepository.Verify(x => x.MarkUpdated(pool), Times.Once);
            })
            .ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(pool.Name, Is.EqualTo("Pool"));
        Assert.That(pool.Description, Is.EqualTo("Description"));
        Assert.That(first.Position, Is.EqualTo(2));
        Assert.That(second.Position, Is.Zero);

        _tagToPoolRepository.Verify(x => x.Remove(removedTag), Times.Once);
        _tagToPoolRepository.Verify(x => x.Add(It.IsAny<TagToPool>(), Ct), Times.Once);
        _myProblemToPoolRepository.Verify(x => x.Remove(removed), Times.Once);
        _myProblemToPoolRepository.Verify(x => x.Add(It.IsAny<MyProblemToPool>(), Ct), Times.Once);
        _poolRepository.Verify(x => x.MarkUpdated(pool), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [Test]
    public async Task HandleClearsPoolRelations()
    {
        var request = new UpdatePoolCommand(11, 22, " Pool ", " Description ", [], []);

        var pool = ArrangeEditablePool(request);

        var tag = new TagToPool(1, pool.Id);
        var problem = new MyProblemToPool(31, pool.Id, 0);

        _tagToPoolRepository.Setup(x => x.GetByPoolIdAsync(pool.Id, Ct)).ReturnsAsync(new[] { tag });

        _myProblemToPoolRepository.Setup(x => x.GetByPoolIdAsync(pool.Id, Ct))
            .ReturnsAsync(new[] { problem });

        _tagToPoolRepository.Setup(x => x.Remove(tag));

        _myProblemToPoolRepository.Setup(x => x.Remove(problem));

        _poolRepository.Setup(x => x.MarkUpdated(pool));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        _tagToPoolRepository.Verify(x => x.Remove(tag), Times.Once);
        _myProblemToPoolRepository.Verify(x => x.Remove(problem), Times.Once);
        _poolRepository.Verify(x => x.MarkUpdated(pool), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    private Pool ArrangeEditablePool(UpdatePoolCommand request)
    {
        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var pool = TestEntities.WithId(new Pool(11, "Old", ""), 22);

        _poolRepository.Setup(x => x.GetByIdAsync(request.UserId, request.PoolId, Ct)).ReturnsAsync(pool);

        _poolRepository.Setup(x => x.ExistsByNameAsync(request.UserId, "Pool", pool.Id, Ct))
            .ReturnsAsync(false);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, Ct)).ReturnsAsync(true);

        _myProblemRepository.Setup(x => x.AllMyProblemsExistAsync(request.UserId, request.MyProblemsId, Ct))
            .ReturnsAsync(true);

        return pool;
    }

    private void ArrangeExistingPoolWithAvailableName(UpdatePoolCommand request, Pool pool)
    {
        _poolRepository.Setup(x => x.GetByIdAsync(request.UserId, request.PoolId, Ct)).ReturnsAsync(pool);

        _poolRepository.Setup(x => x.ExistsByNameAsync(request.UserId, "Pool", pool.Id, Ct))
            .ReturnsAsync(false);
    }

    private TagToPool ArrangeTagChanges(Pool pool)
    {
        var removedTag = new TagToPool(1, pool.Id);
        var retainedTag = new TagToPool(2, pool.Id);

        _tagToPoolRepository.Setup(x => x.GetByPoolIdAsync(pool.Id, Ct))
            .ReturnsAsync(new[] { removedTag, retainedTag });

        _tagToPoolRepository.Setup(x => x.Remove(removedTag));

        _tagToPoolRepository.Setup(x => x.Add(It.Is<TagToPool>(x => x.TagId == 3 && x.PoolId == pool.Id), Ct));

        return removedTag;
    }

    private (MyProblemToPool First, MyProblemToPool Second, MyProblemToPool Removed) ArrangeProblemChanges(Pool pool)
    {
        var first = new MyProblemToPool(31, pool.Id, 0);
        var second = new MyProblemToPool(32, pool.Id, 1);
        var removed = new MyProblemToPool(34, pool.Id, 2);

        _myProblemToPoolRepository.Setup(x => x.GetByPoolIdAsync(pool.Id, Ct))
            .ReturnsAsync(new[] { first, second, removed });

        _myProblemToPoolRepository.Setup(x => x.Remove(removed));

        _myProblemToPoolRepository.Setup(
            x => x.Add(
                It.Is<MyProblemToPool>(x => x.MyProblemId == 33 && x.PoolId == pool.Id && x.Position == 1),
                Ct));

        return (first, second, removed);
    }
}
