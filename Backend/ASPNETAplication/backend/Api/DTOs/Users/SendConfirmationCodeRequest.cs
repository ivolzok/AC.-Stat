using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Users;

public sealed class SendConfirmationCodeRequest
{
    [Required(ErrorMessage = "Email является обязательным полем")]
    public string Email { get; init; } = null!;
}
