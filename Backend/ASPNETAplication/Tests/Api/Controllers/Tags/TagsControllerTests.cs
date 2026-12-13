using Backend.Application.Tags.Queries.GetTag;
using Backend.Application.Tags.Queries.GetTags;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Api.Controllers.Tags;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Moq;
using Tests.Application;
using System.Text.Json;
using Backend.Application.Tags.DTOs;
using NUnit.Framework;

namespace Tests.Api.Controllers.Tags;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class TagsControllerTests : HandlerTestBase
{
    private readonly Mock<ISender> _sender = new(MockBehavior.Strict);

    private TagsController CreateController(bool authenticated = true) => new(_sender.Object)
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
    public async Task GetTagsDispatchesExpectedRequest()
    {
        var expected = new GetTagsQuery();
        IReadOnlyList<TagDto> response = new[] { new TagDto(73, "sample") };

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetTags(Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetTagDispatchesExpectedRequest()
    {
        var expected = new GetTagQuery(88);
        var response = new TagDto(73, "sample");

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetTag(88, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }
}
