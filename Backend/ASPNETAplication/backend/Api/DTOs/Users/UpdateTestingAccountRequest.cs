using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Users;

public sealed class UpdateTestingAccountRequest
{
    [Required(ErrorMessage = "Платформа является обязательным полем")]
    public string Platform { get; init; } = null!;

    [Required(ErrorMessage = "Ссылка является обязательным полем")]
    public string Link { get; init; } = null!;
}
