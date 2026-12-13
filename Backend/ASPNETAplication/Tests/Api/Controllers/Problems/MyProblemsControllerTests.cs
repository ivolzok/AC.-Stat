using Backend.Api.DTOs.Problems;
using Backend.Api.Extensions;
using Backend.Application.Problems.Commands.DeleteMyProblem;
using Backend.Application.Problems.Commands.UpdateMyProblem;
using Backend.Application.Problems.Queries.GetMyProblem;
using Backend.Application.Problems.Queries.GetMyProblems;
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
internal sealed class MyProblemsControllerTests : HandlerTestBase
{
    private readonly Mock<ISender> _sender = new(MockBehavior.Strict);

    private MyProblemsController CreateController(bool authenticated = true) => new(_sender.Object)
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
    public async Task GetMyProblemsDispatchesExpectedRequest()
    {
        var expected = new GetMyProblemsQuery(7);
        IReadOnlyList<MyProblemDto> response = new[]
        {
            new MyProblemDto(73, new ProblemSummaryDto(73, "sample", "sample"), 73, new[] { "sample" })
        };

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetMyProblems(Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void GetMyProblemsRejectsMissingUser()
    {
        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).GetMyProblems(Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetMyProblemDispatchesExpectedRequest()
    {
        var expected = new GetMyProblemQuery(7, 88);
        var response = new MyProblemDetailsDto(
            73,
            new SystemProblemDto(73, "sample", "sample", "sample", 73, new[] { "sample" }),
            73,
            new[] { "sample" });

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetMyProblem(88, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task UpdateMyProblemDispatchesExpectedRequest()
    {
        var request = CreateUpdateMyProblemRequest();
        var expected = new UpdateMyProblemCommand(7, 88, request.TagsId, 42);

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().UpdateMyProblem(88, request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Данные изменены"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void UpdateMyProblemRejectsMissingUser()
    {
        var request = CreateUpdateMyProblemRequest();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).UpdateMyProblem(88, request, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task DeleteMyProblemDispatchesExpectedRequest()
    {
        var expected = new DeleteMyProblemCommand(7, 88);

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().DeleteMyProblem(88, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Задача удалена из личного архива"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void DeleteMyProblemRejectsMissingUser()
    {
        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).DeleteMyProblem(88, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    private static UpdateMyProblemRequest CreateUpdateMyProblemRequest() => new()
    {
        TagsId = new[] { 12, 14 },
        Rate = 42
    };
}
