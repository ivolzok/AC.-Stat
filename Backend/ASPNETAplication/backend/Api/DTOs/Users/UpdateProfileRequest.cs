using System.ComponentModel.DataAnnotations;
using Backend.Domain.Entities.Users;

namespace Backend.Api.DTOs.Users;

public sealed class UpdateProfileRequest : IValidatableObject
{
    [Required(ErrorMessage = "Имя не может быть пустым")]
    public string Name { get; init; } = null!;

    [Required(AllowEmptyStrings = true, ErrorMessage = "Поле организации обязательно")]
    public string Organization { get; init; } = null!;

    [Required(ErrorMessage = "Статус является обязательным полем")]
    public string Status { get; init; } = null!;
    
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Name is not null && Name.Trim().Length > User.MaxLength)
        {
            yield return new ValidationResult(
                $"Максимальная длина {User.MaxLength} символов",
                new[] { nameof(Name) });
        }

        if (Organization is not null && Organization.Trim().Length > User.MaxLength)
        {
            yield return new ValidationResult(
                $"Максимальная длина {User.MaxLength} символов",
                new[] { nameof(Organization) });
        }
    }
}
