using Backend.Api.DTOs.Contests;
using Backend.Application.Contests.Commands.CreateContest;
using Backend.Application.Contests.Commands.DeleteContest;
using Backend.Application.Contests.Commands.UpdateContest;
using Backend.Application.Contests.DTOs;
using Backend.Application.Contests.Queries.GetContest;
using Backend.Application.Contests.Queries.GetContestProblem;
using Backend.Application.Contests.Queries.GetContests;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Backend.Api.Controllers.Contests;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Moq;
using Tests.Application;
using System.Text.Json;
using NUnit.Framework;

namespace Tests.Api.Controllers.Contests;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ContestsControllerTests : HandlerTestBase
{
    private readonly Mock<ISender> _sender = new(MockBehavior.Strict);

    private ContestsController CreateController(bool authenticated = true) => new(_sender.Object)
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = authenticated ? new ClaimsPrincipal(new ClaimsIdentity(
                    new[] { new Claim("sub", "7") },
                    "test")) : new ClaimsPrincipal()
            }
        }
    };

    [Test]
    public async Task GetContestsDispatchesExpectedRequest()
    {
        var expected = new GetContestsQuery(7, 11);
        IReadOnlyList<ContestDto> response = new[]
        {
            new ContestDto(
                73,
                "sample",
                "sample",
                73,
                new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc))
        };

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetContests(11, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void GetContestsRejectsMissingUser()
    {
        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).GetContests(11, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task CreateContestDispatchesExpectedRequest()
    {
        var request = BuildCreateContestRequest();

        _sender.Setup(
            x => x.Send(
                It.Is<CreateContestCommand>(command => MatchesCreateContest(command)),
                Ct))
            .Returns(Task.CompletedTask);

        var result = await CreateController().CreateContest(11, request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<ObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(201));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("контест создан"));

        _sender.Verify(
            x => x.Send(
                It.Is<CreateContestCommand>(command => MatchesCreateContest(command)),
                Ct),
            Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void CreateContestRejectsMissingUser()
    {
        var request = BuildCreateContestRequest();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).CreateContest(11, request, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetContestDispatchesExpectedRequest()
    {
        var expected = new GetContestQuery(7, 11, 22);
        var response = CreateContestDetails();

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetContest(11, 22, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task UpdateContestDispatchesExpectedRequest()
    {
        var request = new UpdateContestRequest
        {
            Name = " Contest ",
            Description = " Desc ",
            StartsAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            EndsAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddHours(1)
        };
        var expected = new UpdateContestCommand(
            7,
            11,
            22,
            "Contest",
            "Desc",
            new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddHours(1));

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().UpdateContest(11, 22, request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Контест обновлен"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task DeleteContestDispatchesExpectedRequest()
    {
        var expected = new DeleteContestCommand(7, 11, 22);

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().DeleteContest(11, 22, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Контест удален"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void DeleteContestRejectsMissingUser()
    {
        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).DeleteContest(11, 22, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetContestProblemDispatchesExpectedRequest()
    {
        var expected = new GetContestProblemQuery(7, 11, 22, 33);
        var response = new ContestProblemDetailsDto(
            73,
            "sample",
            new ContestProblemStatementDto(73, "sample", "sample", "sample", "sample"),
            73,
            new[] { "sample" },
            73);

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetContestProblem(11, 22, 33, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    private static CreateContestRequest BuildCreateContestRequest() => new()
    {
        Name = " Contest ",
        Description = " Desc ",
        StartsAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
        EndsAt = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddHours(1),
        Pool = new ContestPoolRequest
        {
            Id = 34,
            Problems = new[]
            {
                new ContestProblemPointsRequest
                {
                    MyProblemId = 45,
                    Points = 67
                },
                new ContestProblemPointsRequest
                {
                    MyProblemId = 46,
                    Points = 89
                }
            }
        }
    };

    private static bool MatchesCreateContest(CreateContestCommand command) =>
        command.UserId == 7
        && command.GroupId == 11
        && command.Name == "Contest"
        && command.Description == "Desc"
        && command.StartsAt == new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc)
        && command.EndsAt == new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc).AddHours(1)
        && command.PoolId == 34
        && command.Problems.SequenceEqual(new[]
        {
            new ContestProblemPointsDto(45, 67),
            new ContestProblemPointsDto(46, 89)
        });

    private static ContestDetailsDto CreateContestDetails()
    {
        var response = new ContestDetailsDto(
            73,
            "sample",
            "sample",
            new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            73,
            new[]
            {
                new ContestProblemDto(
                    73,
                    "sample",
                    new ContestProblemInfoDto(73, "sample", "sample", "sample"),
                    73,
                    new[] { "sample" },
                    73)
            });

        return response;
    }
}
