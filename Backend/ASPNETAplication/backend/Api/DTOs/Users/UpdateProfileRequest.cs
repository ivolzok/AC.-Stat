using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Users;

public sealed class UpdateProfileRequest
{
    [Required(ErrorMessage = "Имя не может быть пустым")]
    [StringLength(150, ErrorMessage = "Длина поля не более 150 символов")]
    public string Name { get; init; } = null!;

    [Required(AllowEmptyStrings = true, ErrorMessage = "Поле организации обязательно")]
    [StringLength(150, ErrorMessage = "Длина поля не более 150 символов")]
    public string Organization { get; init; } = null!;

    [Required(ErrorMessage = "Статус является обязательным полем")]
    public string Status { get; init; } = null!;
}
