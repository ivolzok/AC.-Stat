using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Users;

public sealed class LoginRequest
{
    [Required(ErrorMessage = "Email является обязательным полем")]
    public string Email { get; init; } = null!;

    [Required(ErrorMessage = "Пароль является обязательным полем")]
    public string Password { get; init; } = null!;
}
