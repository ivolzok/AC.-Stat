using Backend.Api.DTOs.Pools;
using Backend.Api.Extensions;
using Backend.Application.Pools.Commands.CreatePool;
using Backend.Application.Pools.Commands.DeletePool;
using Backend.Application.Pools.Commands.UpdatePool;
using Backend.Application.Pools.Queries.GetPool;
using Backend.Application.Pools.Queries.GetPools;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Api.Controllers.Pools;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Moq;
using Tests.Application;
using System.Text.Json;
using Backend.Application.Pools.DTOs;
using Backend.Application.Problems.DTOs;
using NUnit.Framework;

namespace Tests.Api.Controllers.Pools;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class PoolsControllerTests : HandlerTestBase
{
    private readonly Mock<ISender> _sender = new(MockBehavior.Strict);

    private PoolsController CreateController(bool authenticated = true) => new(_sender.Object)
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
    public async Task GetPoolsDispatchesExpectedRequest()
    {
        var expected = new GetPoolsQuery(7);
        IReadOnlyList<PoolDto> response = new[]
        {
            new PoolDto(73, "sample", "sample", new[] { "sample" }, 73)
        };

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetPools(Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void GetPoolsRejectsMissingUser()
    {
        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).GetPools(Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task CreatePoolDispatchesExpectedRequest()
    {
        var request = CreateSavePoolRequest();
        var expected = new CreatePoolCommand(7, "Pool", "Desc", request.TagsId, request.MyProblemsId);

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().CreatePool(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<ObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(201));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Пул создан"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void CreatePoolRejectsMissingUser()
    {
        var request = CreateSavePoolRequest();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).CreatePool(request, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetPoolDispatchesExpectedRequest()
    {
        var expected = new GetPoolQuery(7, 66);
        var response = new PoolDetailsDto(
            73,
            "sample",
            "sample",
            new[] { "sample" },
            new[]
            {
                new MyProblemDto(73, new ProblemSummaryDto(73, "sample", "sample"), 73, new[] { "sample" })
            });

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetPool(66, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task UpdatePoolDispatchesExpectedRequest()
    {
        var request = CreateSavePoolRequest();
        var expected = new UpdatePoolCommand(7, 66, "Pool", "Desc", request.TagsId, request.MyProblemsId);

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().UpdatePool(66, request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Пул изменен"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task DeletePoolDispatchesExpectedRequest()
    {
        var expected = new DeletePoolCommand(7, 66);

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController().DeletePool(66, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Пул удалён"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void DeletePoolRejectsMissingUser()
    {
        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(authenticated: false).DeletePool(66, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    private static SavePoolRequest CreateSavePoolRequest() => new()
    {
        Name = " Pool ",
        Description = " Desc ",
        TagsId = new[] { 12, 14 },
        MyProblemsId = new[] { 21, 23 }
    };
}
