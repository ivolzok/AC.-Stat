using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Pools.Commands.CreatePool;
using Backend.Domain.Entities.Pools;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Pools.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class CreatePoolHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IPoolRepository> _poolRepository = new(MockBehavior.Strict);
    private readonly Mock<IMyProblemRepository> _myProblemRepository = new(MockBehavior.Strict);
    private readonly Mock<ITagRepository> _tagRepository = new(MockBehavior.Strict);
    private readonly Mock<IMyProblemToPoolRepository> _myProblemToPoolRepository = new(MockBehavior.Strict);
    private readonly Mock<ITagToPoolRepository> _tagToPoolRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private CreatePoolHandler CreateHandler() => new(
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
        var request = new CreatePoolCommand(11, " Pool ", " Description ", [1, 2], [31, 32]);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        var exception = RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Forbidden);

        Assert.That(exception.Message, Is.EqualTo("Недостаточно прав для доступа к пулам"));
    }

    [Test]
    public void HandleRejectsDuplicateName()
    {
        var request = new CreatePoolCommand(11, " Pool ", " Description ", [1, 2], [31, 32]);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        _poolRepository.Setup(x => x.ExistsByNameAsync(request.UserId, "Pool", null, Ct)).ReturnsAsync(true);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Conflict);
    }

    [Test]
    public void HandleRejectsUnknownTags()
    {
        var request = new CreatePoolCommand(11, " Pool ", " Description ", [1, 2], [31, 32]);

        ArrangeAvailablePoolName(request);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "tagsId");
    }

    [Test]
    public void HandleRejectsProblemsOutsideUserArchive()
    {
        var request = new CreatePoolCommand(11, " Pool ", " Description ", [1, 2], [31, 32]);

        ArrangeAvailablePoolName(request);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, Ct)).ReturnsAsync(true);

        _myProblemRepository.Setup(x => x.AllMyProblemsExistAsync(request.UserId, request.MyProblemsId, Ct))
            .ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public async Task HandleCreatesPoolWithOrderedProblemsAndTags()
    {
        var request = new CreatePoolCommand(11, " Pool ", " Description ", [1, 2], [31, 32]);

        ArrangeValidPoolCreation(request);
        Pool? pool = null;
        var tags = new List<TagToPool>();
        var problems = new List<MyProblemToPool>();

        _poolRepository.Setup(x => x.Add(It.IsAny<Pool>(), Ct))
            .Callback<Pool, CancellationToken>((item, _) => pool = item);

        _tagToPoolRepository.Setup(x => x.Add(It.IsAny<TagToPool>(), Ct))
            .Callback<TagToPool, CancellationToken>((item, _) => tags.Add(item));

        _myProblemToPoolRepository.Setup(x => x.Add(It.IsAny<MyProblemToPool>(), Ct))
            .Callback<MyProblemToPool, CancellationToken>((item, _) => problems.Add(item));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct))
            .Callback(() =>
            {
                Assert.That(pool, Is.Not.Null);
                Assert.That(tags, Has.Count.EqualTo(request.TagsId.Count));
                Assert.That(problems, Has.Count.EqualTo(request.MyProblemsId.Count));
            })
            .ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        AssertCreatedPool(request, pool, tags, problems);

        _poolRepository.Verify(x => x.Add(It.IsAny<Pool>(), Ct), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [Test]
    public async Task HandleAllowsEmptyPool()
    {
        var request = new CreatePoolCommand(11, " Pool ", " Description ", [], []);

        ArrangeValidPoolCreation(request);

        _poolRepository.Setup(x => x.Add(It.Is<Pool>(item => item.UserId == request.UserId), Ct));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        _poolRepository.Verify(x => x.Add(It.IsAny<Pool>(), Ct), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    private void ArrangeValidPoolCreation(CreatePoolCommand request)
    {
        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        _poolRepository.Setup(x => x.ExistsByNameAsync(request.UserId, "Pool", null, Ct)).ReturnsAsync(false);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, Ct)).ReturnsAsync(true);

        _myProblemRepository.Setup(x => x.AllMyProblemsExistAsync(request.UserId, request.MyProblemsId, Ct))
            .ReturnsAsync(true);
    }

    private void ArrangeAvailablePoolName(CreatePoolCommand request)
    {
        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        _poolRepository.Setup(x => x.ExistsByNameAsync(request.UserId, "Pool", null, Ct)).ReturnsAsync(false);
    }

    private static void AssertCreatedPool(
        CreatePoolCommand request,
        Pool? pool,
        List<TagToPool> tags,
        List<MyProblemToPool> problems)
    {
        Assert.That(pool, Is.Not.Null);
        var savedPool = pool!;
        Assert.That(savedPool.UserId, Is.EqualTo(request.UserId));
        Assert.That(savedPool.Name, Is.EqualTo("Pool"));
        Assert.That(savedPool.Description, Is.EqualTo("Description"));
        Assert.That(tags.Select(x => x.TagId), Is.EquivalentTo(request.TagsId));
        Assert.That(problems.Select(x => x.MyProblemId), Is.EqualTo(request.MyProblemsId));
        Assert.That(problems.Select(x => x.Position), Is.EqualTo(new[] { 0, 1 }));
        Assert.That(tags.All(x => ReferenceEquals(x.Pool, pool)), Is.True);
        Assert.That(problems.All(x => ReferenceEquals(x.Pool, pool)), Is.True);
    }
}
