using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Users;

public sealed class RegisterRequest
{
    [Required(ErrorMessage = "Email является обязательным полем")]
    public string Email { get; init; } = null!;

    [Required(ErrorMessage = "Пароль является обязательным полем")]
    [MinLength(8, ErrorMessage = "Пароль должен содержать не менее 8 символов")]
    public string Password { get; init; } = null!;
}
