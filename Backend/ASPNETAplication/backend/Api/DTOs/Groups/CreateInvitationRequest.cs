using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Groups;

public sealed class CreateInvitationRequest
{
    [Required(ErrorMessage = "Поле обязательно")]
    [Range(1, int.MaxValue, ErrorMessage = "Поле должно быть положительным числом")]
    public int? MaxUses { get; init; } = null!;

    [Required(ErrorMessage = "Допустимые роли: student, manager")]
    public string Role { get; init; } = null!;
}
