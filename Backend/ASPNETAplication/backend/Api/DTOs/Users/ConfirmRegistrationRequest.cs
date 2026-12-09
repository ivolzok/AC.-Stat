using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Users;

public sealed class ConfirmRegistrationRequest
{
    [Required(ErrorMessage = "Email является обязательным полем")]
    public string Email { get; init; } = null!;

    [Required(ErrorMessage = "Пароль является обязательным полем")]
    public string Password { get; init; } = null!;

    [Required(ErrorMessage = "Код является обязательным полем")]
    [Range(1000000, 9999999, ErrorMessage = "Некорректный формат кода")]
    public int? Code { get; init; }
}
