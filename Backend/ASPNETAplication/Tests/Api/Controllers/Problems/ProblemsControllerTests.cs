using Backend.Api.DTOs.Problems;
using Backend.Api.Extensions;
using Backend.Application.Problems.Commands.CreateProblem;
using Backend.Application.Problems.Queries.GetProblem;
using Backend.Application.Problems.Queries.GetProblems;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Api.Controllers.Problems;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Moq;
using Tests.Application;
using System.Text.Json;
using Backend.Application.Problems.DTOs;
using NUnit.Framework;

namespace Tests.Api.Controllers.Problems;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ProblemsControllerTests : HandlerTestBase
{
    private readonly Mock<ISender> _sender = new(MockBehavior.Strict);

    private ProblemsController CreateController(bool authenticated = true) => new(_sender.Object)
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
    public async Task GetProblemsDispatchesExpectedRequest()
    {
        var expected = new GetProblemsQuery(7);
        IReadOnlyList<SystemProblemDto> response = new[]
        {
            new SystemProblemDto(73, "sample", "sample", "sample", 73, new[] { "sample" })
        };

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetProblems(Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void GetProblemsRejectsMissingUser()
    {
        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).GetProblems(Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetProblemDispatchesExpectedRequest()
    {
        var expected = new GetProblemQuery(7, 77);
        var response = new SystemProblemDetailsDto(
            73,
            "sample",
            "sample",
            "sample",
            73,
            new[] { "sample" },
            "sample",
            true);

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetProblem(77, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task CreateProblemDispatchesExpectedRequest()
    {
        var request = BuildCreateProblemRequest();
        var expected = new CreateProblemCommand(7, "problem", request.TagsId, 42);

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().CreateProblem(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<ObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(201));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Задача добавлена"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void CreateProblemRejectsMissingUser()
    {
        var request = BuildCreateProblemRequest();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).CreateProblem(request, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    private static CreateProblemRequest BuildCreateProblemRequest() => new()
    {
        Link = " problem ",
        TagsId = new[] { 12, 14 },
        Rate = 42
    };
}
