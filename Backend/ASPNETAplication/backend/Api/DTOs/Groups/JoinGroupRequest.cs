using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Groups;

public sealed class JoinGroupRequest
{
    [Required(ErrorMessage = "Некорректная инвайт-ссылка")]
    public string Link { get; init; } = null!;
}
