using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Groups;

public sealed class UpdateMemberRoleRequest
{
    [Required(ErrorMessage = "Допустимые роли: student, manager")]
    public string Role { get; init; } = null!;
}
