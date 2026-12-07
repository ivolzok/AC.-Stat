using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Groups;

public sealed class CreateGroupRequest
{
    [Required(ErrorMessage = "Имя не может быть пустым")]
    [StringLength(100, ErrorMessage = "Максимальная длина 100 символов")]
    public string Name { get; init; } = null!;

    [Required(AllowEmptyStrings = true, ErrorMessage = "Описание группы должно быть указано")]
    [StringLength(1000, ErrorMessage = "Максимальная длина 1000 символов")]
    public string Description { get; init; } = null!;
}
