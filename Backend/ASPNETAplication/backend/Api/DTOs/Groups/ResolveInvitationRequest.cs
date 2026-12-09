using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Groups;

public sealed class ResolveInvitationRequest
{
    [Required(ErrorMessage = "Некорректная инвайт-ссылка")]
    public string Link { get; init; } = null!;
}
