using Backend.Application.Users.Queries.GetUser;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Backend.Api.Controllers.Users;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using Moq;
using Tests.Application;
using System.Text.Json;
using Backend.Application.Users.DTOs;
using NUnit.Framework;

namespace Tests.Api.Controllers.Users;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class UsersControllerTests : HandlerTestBase
{
    private readonly Mock<ISender> _sender = new(MockBehavior.Strict);

    private UsersController CreateController(bool authenticated = true) => new(_sender.Object)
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
    public async Task GetUserDispatchesExpectedRequest()
    {
        var expected = new GetUserQuery(88);
        var response = new UserDto(73, "sample", "sample", "sample");

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController().GetUser(88, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }
}
