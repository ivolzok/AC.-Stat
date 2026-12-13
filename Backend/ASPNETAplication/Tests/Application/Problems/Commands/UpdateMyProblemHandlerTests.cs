using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Problems.Commands.UpdateMyProblem;
using Backend.Domain.Entities.Problems;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Problems.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UpdateMyProblemHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IMyProblemRepository> _myProblemRepository = new(MockBehavior.Strict);
    private readonly Mock<ITagRepository> _tagRepository = new(MockBehavior.Strict);
    private readonly Mock<ITagToMyProblemRepository> _tagToMyProblemRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private UpdateMyProblemHandler CreateHandler() => new(
        _userRepository.Object,
        _myProblemRepository.Object,
        _tagRepository.Object,
        _tagToMyProblemRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new UpdateMyProblemCommand(11, 22, [2, 3], 500);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsMissingArchiveProblem()
    {
        var request = new UpdateMyProblemCommand(11, 22, [2, 3], 500);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        _myProblemRepository.Setup(x => x.GetByIdAsync(request.UserId, request.MyProblemId, Ct))
            .ReturnsAsync((MyProblem?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public void HandleRejectsUnknownTags()
    {
        var request = new UpdateMyProblemCommand(11, 22, [2, 3], 500);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var problem = TestEntities.WithId(new MyProblem(11, 33, 200), 22);

        _myProblemRepository.Setup(x => x.GetByIdAsync(request.UserId, request.MyProblemId, Ct))
            .ReturnsAsync(problem);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(
            () => CreateHandler().Handle(request, Ct),
            RequestError.Validation,
            "tagsId");
    }

    [Test]
    public async Task HandleUpdatesRateAndOnlyChangedTags()
    {
        var request = new UpdateMyProblemCommand(11, 22, [2, 3], 500);

        var problem = ArrangeEditableProblem(request);

        var removed = new TagToMyProblem(1, problem.Id);
        var retained = new TagToMyProblem(2, problem.Id);

        _tagToMyProblemRepository.Setup(x => x.GetByMyProblemIdAsync(problem.Id, Ct))
            .ReturnsAsync(new[] { removed, retained });

        _tagToMyProblemRepository.Setup(x => x.Remove(removed));

        _tagToMyProblemRepository.Setup(
            x => x.Add(It.Is<TagToMyProblem>(x => x.TagId == 3 && x.MyProblemId == problem.Id), Ct));

        ArrangeSavingProblem(problem);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(problem.Rate, Is.EqualTo(request.Rate));

        _tagToMyProblemRepository.Verify(x => x.Remove(removed), Times.Once);
        _tagToMyProblemRepository.Verify(x => x.Add(It.IsAny<TagToMyProblem>(), Ct), Times.Once);
        _myProblemRepository.Verify(x => x.MarkUpdated(problem), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    [Test]
    public async Task HandleAllowsRemovingAllTags()
    {
        var request = new UpdateMyProblemCommand(11, 22, [], 500);

        var problem = ArrangeEditableProblem(request);

        var tag = new TagToMyProblem(1, problem.Id);

        _tagToMyProblemRepository.Setup(x => x.GetByMyProblemIdAsync(problem.Id, Ct))
            .ReturnsAsync(new[] { tag });

        _tagToMyProblemRepository.Setup(x => x.Remove(tag));

        ArrangeSavingProblem(problem);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        Assert.That(problem.Rate, Is.EqualTo(request.Rate));

        _tagToMyProblemRepository.Verify(x => x.Remove(tag), Times.Once);
        _myProblemRepository.Verify(x => x.MarkUpdated(problem), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }

    private MyProblem ArrangeEditableProblem(UpdateMyProblemCommand request)
    {
        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var problem = TestEntities.WithId(new MyProblem(11, 33, 200), 22);

        _myProblemRepository.Setup(x => x.GetByIdAsync(request.UserId, request.MyProblemId, Ct))
            .ReturnsAsync(problem);

        _tagRepository.Setup(x => x.AllTagsExistAsync(request.TagsId, Ct)).ReturnsAsync(true);

        return problem;
    }

    private void ArrangeSavingProblem(MyProblem problem)
    {
        _myProblemRepository.Setup(x => x.MarkUpdated(problem));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);
    }
}
