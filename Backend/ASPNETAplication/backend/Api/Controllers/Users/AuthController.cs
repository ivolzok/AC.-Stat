using Backend.Api.DTOs.Users;
using Backend.Application.Exceptions;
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

    public AuthController(ISender sender)
    {
        _sender = sender;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken ct)
    {
        var command = new RegisterCommand(request.Email, request.Password);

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
        var command = new SendConfirmationCodeCommand(request.Email);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = $"Код подтверждения отправлен на {request.Email}"
        });
    }

    [HttpPost("register/confirmation-code")]
    [AllowAnonymous]
    public async Task<IActionResult> ConfirmRegistration(
        [FromBody] ConfirmRegistrationRequest request,
        CancellationToken ct)
    {
        var command = new ConfirmRegistrationCommand(
            request.Email,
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
        var command = new LoginCommand(request.Email, request.Password);

        var response = await _sender.Send(command, ct);

        return Ok(response);
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        GetCurrentUserId();

        return Ok(new
        {
            message = "Успешный выход"
        });
    }

    [HttpGet("me")]
    public async Task<IActionResult> GetMe(CancellationToken ct)
    {
        var query = new GetMeQuery(GetCurrentUserId());

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPut("me")]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken ct)
    {
        var command = new UpdateProfileCommand(
            GetCurrentUserId(),
            request.Name,
            request.Organization,
            request.Status);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Данные обновлены"
        });
    }

    [HttpGet("me/testing-accounts")]
    public async Task<IActionResult> GetTestingAccounts(CancellationToken ct)
    {
        var query = new GetTestingAccountsQuery(GetCurrentUserId());

        var response = await _sender.Send(query, ct);

        return Ok(response);
    }

    [HttpPut("me/testing-accounts")]
    public async Task<IActionResult> UpdateTestingAccount(
        [FromBody] UpdateTestingAccountRequest request,
        CancellationToken ct)
    {
        var command = new UpdateTestingAccountCommand(
            GetCurrentUserId(),
            request.Platform,
            request.Link);

        await _sender.Send(command, ct);

        return Ok(new
        {
            message = "Ссылка сохранена"
        });
    }

    private int GetCurrentUserId()
    {
        var value = User.FindFirst("sub")?.Value;

        if (!int.TryParse(value, out var userId) || userId <= 0)
            throw new RequestException(RequestError.Unauthorized, "Требуется авторизация");

        return userId;
    }
}
