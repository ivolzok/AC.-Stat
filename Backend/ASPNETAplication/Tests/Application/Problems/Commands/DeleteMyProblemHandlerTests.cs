using Backend.Application.Exceptions;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Problems.Commands.DeleteMyProblem;
using Backend.Domain.Entities.Problems;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Problems.Commands;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class DeleteMyProblemHandlerTests : HandlerTestBase
{
    private readonly Mock<IUserRepository> _userRepository = new(MockBehavior.Strict);
    private readonly Mock<IMyProblemRepository> _myProblemRepository = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unitOfWork = new(MockBehavior.Strict);

    private DeleteMyProblemHandler CreateHandler() => new(
        _userRepository.Object,
        _myProblemRepository.Object,
        _unitOfWork.Object);

    [Test]
    public void HandleRejectsNonTeacher()
    {
        var request = new DeleteMyProblemCommand(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(false);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.Forbidden);
    }

    [Test]
    public void HandleRejectsMissingEntity()
    {
        var request = new DeleteMyProblemCommand(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        _myProblemRepository.Setup(x => x.GetByIdAsync(request.UserId, request.MyProblemId, Ct))
            .ReturnsAsync((MyProblem?)null);

        RequestAssertions.ThrowsAsync(() => CreateHandler().Handle(request, Ct), RequestError.NotFound);
    }

    [Test]
    public async Task HandleRemovesEntityAndSaves()
    {
        var request = new DeleteMyProblemCommand(11, 22);

        _userRepository.Setup(x => x.IsTeacherAsync(request.UserId, Ct)).ReturnsAsync(true);

        var entity = new MyProblem(11, 33, 300);

        _myProblemRepository.Setup(x => x.GetByIdAsync(request.UserId, request.MyProblemId, Ct))
            .ReturnsAsync(entity);

        _myProblemRepository.Setup(x => x.Remove(entity));

        _unitOfWork.Setup(x => x.SaveChangesAsync(Ct)).ReturnsAsync(1);

        await CreateHandler().Handle(request, Ct).ConfigureAwait(false);

        _myProblemRepository.Verify(x => x.Remove(entity), Times.Once);
        _unitOfWork.Verify(x => x.SaveChangesAsync(Ct), Times.Once);
    }
}
