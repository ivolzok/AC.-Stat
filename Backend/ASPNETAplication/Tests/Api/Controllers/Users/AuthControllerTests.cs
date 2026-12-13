using Backend.Api.DTOs.Users;
using Backend.Api.Extensions;
using Backend.Application.Exceptions;
using System.Threading.RateLimiting;
using Backend.Application.Users.Commands.ConfirmRegistration;
using Backend.Application.Users.Commands.Login;
using Backend.Application.Users.Commands.Register;
using Backend.Application.Users.Commands.SendConfirmationCode;
using Backend.Application.Users.Commands.UpdateProfile;
using Backend.Application.Users.Commands.UpdateTestingAccount;
using Backend.Application.Users.Queries.GetMe;
using Backend.Application.Users.Queries.GetTestingAccounts;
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
internal sealed class AuthControllerTests : HandlerTestBase
{
    private readonly Mock<ISender> _sender = new(MockBehavior.Strict);

    private AuthController CreateController(
        PartitionedRateLimiter<string> limiter,
        bool authenticated = true) => new(_sender.Object, limiter)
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

    private static PartitionedRateLimiter<string> CreateLimiter() => PartitionedRateLimiter.Create<string, string>(
        email => RateLimitPartition.GetNoLimiter(email));

    [Test]
    public async Task RegisterDispatchesExpectedRequest()
    {
        using var limiter = CreateLimiter();
        var request = new RegisterRequest
        {
            Email = " User@Example.Test ",
            Password = " password "
        };
        var expected = new RegisterCommand("User@Example.Test", " password ");

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController(limiter).Register(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Для завершения регистрации подтвердите почту"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task SendConfirmationCodeDispatchesExpectedRequest()
    {
        using var limiter = CreateLimiter();
        var request = new SendConfirmationCodeRequest
        {
            Email = " User@Example.Test "
        };
        var expected = new SendConfirmationCodeCommand("User@Example.Test");

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController(limiter).SendConfirmationCode(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Код подтверждения отправлен на User@Example.Test"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task ConfirmRegistrationDispatchesExpectedRequest()
    {
        using var limiter = CreateLimiter();
        var request = new ConfirmRegistrationRequest
        {
            Email = " User@Example.Test ",
            Password = " password ",
            Code = 1234567
        };
        var expected = new ConfirmRegistrationCommand("user@example.test", " password ", 1234567);

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController(limiter).ConfirmRegistration(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Почта подтверждена"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task LoginDispatchesExpectedRequest()
    {
        using var limiter = CreateLimiter();
        var request = new LoginRequest
        {
            Email = " User@Example.Test ",
            Password = " password "
        };
        var expected = new LoginCommand("User@Example.Test", " password ");
        var response = new LoginResponse("sample", "sample");

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController(limiter).Login(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetMeDispatchesExpectedRequest()
    {
        using var limiter = CreateLimiter();
        var expected = new GetMeQuery(7);
        var response = new CurrentUserDto(73, "sample", "sample", "sample", "sample");

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController(limiter).GetMe(Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void GetMeRejectsMissingUser()
    {
        using var limiter = CreateLimiter();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(limiter, authenticated: false).GetMe(Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task UpdateProfileDispatchesExpectedRequest()
    {
        using var limiter = CreateLimiter();
        var request = CreateUpdateProfileRequest();
        var expected = new UpdateProfileCommand(7, "User", "Org", "Teacher");

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController(limiter).UpdateProfile(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Данные обновлены"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void UpdateProfileRejectsMissingUser()
    {
        using var limiter = CreateLimiter();
        var request = CreateUpdateProfileRequest();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(limiter, authenticated: false).UpdateProfile(request, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task GetTestingAccountsDispatchesExpectedRequest()
    {
        using var limiter = CreateLimiter();
        var expected = new GetTestingAccountsQuery(7);
        IReadOnlyList<TestingAccountDto> response = new[] { new TestingAccountDto("sample", "sample") };

        _sender.Setup(x => x.Send(expected, Ct)).ReturnsAsync(response);

        var result = await CreateController(limiter).GetTestingAccounts(Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(body.Value, Is.SameAs(response));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void GetTestingAccountsRejectsMissingUser()
    {
        using var limiter = CreateLimiter();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(limiter, authenticated: false).GetTestingAccounts(Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public async Task UpdateTestingAccountDispatchesExpectedRequest()
    {
        using var limiter = CreateLimiter();
        var request = CreateUpdateTestingAccountRequest();
        var expected = new UpdateTestingAccountCommand(7, "Timus", "account");

        _sender.Setup(x => x.Send(expected, Ct)).Returns(Task.CompletedTask);

        var result = await CreateController(limiter).UpdateTestingAccount(request, Ct).ConfigureAwait(false);

        Assert.That(result, Is.TypeOf<OkObjectResult>());
        var body = (ObjectResult)result;
        Assert.That(body.StatusCode, Is.EqualTo(200));
        Assert.That(
            JsonSerializer.SerializeToElement(body.Value).GetProperty("message").GetString(),
            Is.EqualTo("Ссылка сохранена"));

        _sender.Verify(x => x.Send(expected, Ct), Times.Once);
        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void UpdateTestingAccountRejectsMissingUser()
    {
        using var limiter = CreateLimiter();
        var request = CreateUpdateTestingAccountRequest();

        var error = Assert.ThrowsAsync<Backend.Application.Exceptions.RequestException>(
            () => CreateController(limiter, authenticated: false).UpdateTestingAccount(request, Ct));

        Assert.That(error!.Error, Is.EqualTo(Backend.Application.Exceptions.RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void LogoutReturnsMessageWithoutDispatch()
    {
        using var limiter = CreateLimiter();
        var result = CreateController(limiter).Logout();
        Assert.That(result, Is.TypeOf<OkObjectResult>());
        Assert.That(
            JsonSerializer.SerializeToElement(((OkObjectResult)result).Value).GetProperty("message").GetString(),
            Is.EqualTo("Успешный выход"));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void LogoutRejectsMissingUser()
    {
        using var limiter = CreateLimiter();

        var error = Assert.Throws<RequestException>(() => CreateController(limiter, authenticated: false).Logout());

        Assert.That(error!.Error, Is.EqualTo(RequestError.Unauthorized));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void ConfirmRegistrationRejectsExhaustedEmailPartition()
    {
        using var limiter = PartitionedRateLimiter.Create<string, string>(
            email => RateLimitPartition.GetFixedWindowLimiter(
                email,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 1,
                    QueueLimit = 0,
                    Window = TimeSpan.FromMinutes(1),
                    AutoReplenishment = false
                }));
        using var lease = limiter.AttemptAcquire("user@example.test");
        Assert.That(lease.IsAcquired, Is.True);
        var request = new ConfirmRegistrationRequest
        {
            Email = " USER@EXAMPLE.TEST ",
            Password = "password",
            Code = 1234567
        };

        var error = Assert.ThrowsAsync<RequestException>(
            () => CreateController(limiter).ConfirmRegistration(request, Ct));

        Assert.That(error!.Error, Is.EqualTo(RequestError.TooManyRequests));
        Assert.That(error.RetryAfterSeconds, Is.InRange(2, 60));
        Assert.That(error.Title, Is.EqualTo("Слишком частая проверка кода подтверждения"));
        Assert.That(error.Message, Is.EqualTo($"Повторите проверку кода через {error.RetryAfterSeconds} сек."));

        _sender.VerifyNoOtherCalls();
    }

    [Test]
    public void ConfirmRegistrationHonorsCancellation()
    {
        using var limiter = CreateLimiter();
        var request = new ConfirmRegistrationRequest
        {
            Email = "user@example.test",
            Password = "password",
            Code = 1234567
        };
        Assert.CatchAsync<OperationCanceledException>(
            () => CreateController(limiter).ConfirmRegistration(request, new CancellationToken(true)));

        _sender.VerifyNoOtherCalls();
    }

    private static UpdateProfileRequest CreateUpdateProfileRequest() => new()
    {
        Name = " User ",
        Organization = " Org ",
        Status = " Teacher "
    };

    private static UpdateTestingAccountRequest CreateUpdateTestingAccountRequest() => new()
    {
        Platform = " Timus ",
        Link = " account "
    };
}
