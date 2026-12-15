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

namespace Backend.Api.Controllers.Users;

[ApiController]
[Route("api/v1/auth")]
[Authorize]
public sealed class AuthController : ControllerBase
{
    private readonly ISender _sender;
    private readonly PartitionedRateLimiter<string> _confirmationCodeRateLimiter;

    public AuthController(
        ISender sender,
        PartitionedRateLimiter<string> confirmationCodeRateLimiter)
    {
        _sender = sender;
        _confirmationCodeRateLimiter = confirmationCodeRateLimiter;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var command = new RegisterCommand(request.Email.Trim(), request.Password);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Для завершения регистрации подтвердите почту"
        });
    }

    [HttpPost("register/confirmation")]
    [AllowAnonymous]
    public async Task<IActionResult> SendConfirmationCode(
        [FromBody] SendConfirmationCodeRequest request,
        CancellationToken ct)
    {
        var command = new SendConfirmationCodeCommand(request.Email.Trim());

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = $"Код подтверждения отправлен на {request.Email.Trim()}"
        });
    }

    [HttpPost("register/confirmation-code")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmRegistration(
        [FromBody] ConfirmRegistrationRequest request,
        CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        ct.ThrowIfCancellationRequested();

        using var lease = _confirmationCodeRateLimiter.AttemptAcquire(email);
        if (!lease.IsAcquired)
        {
            var seconds = lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                ? Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds))
                : 60;

            throw new RequestException(
                RequestError.TooManyRequests,
                $"Повторите проверку кода через {seconds} сек.",
                title: "Слишком частая проверка кода подтверждения",
                retryAfterSeconds: seconds);
        }

        var command = new ConfirmRegistrationCommand(
            email,
            request.Password,
            request.Code!.Value);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Почта подтверждена"
        });
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var command = new LoginCommand(request.Email.Trim(), request.Password);

        var response = await _sender.Send(command, ct);

        return Ok(response);
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        User.GetCurrentUserId();

        return Ok(new
        {
            message = "Успешный выход"
        });
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken ct)
    {
        var query = new GetMeQuery(User.GetCurrentUserId());

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken ct)
    {
        var command = new UpdateProfileCommand(
            User.GetCurrentUserId(),
            request.Name.Trim(),
            request.Organization.Trim(),
            request.Status.Trim());

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Данные обновлены"
        });
    }

    [HttpGet("me/testing-accounts")]
    public async Task<IActionResult> GetTestingAccounts(CancellationToken ct)
    {
        var query = new GetTestingAccountsQuery(User.GetCurrentUserId());

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPut("me/testing-accounts")]
    public async Task<IActionResult> UpdateTestingAccount(
        [FromBody] UpdateTestingAccountRequest request,
        CancellationToken ct)
    {
        var command = new UpdateTestingAccountCommand(
            User.GetCurrentUserId(),
            request.Platform.Trim(),
            request.Link.Trim());

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Ссылка сохранена"
        });
    }
}
