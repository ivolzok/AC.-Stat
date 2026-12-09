using System.ComponentModel.DataAnnotations;
using Backend.Domain.Entities.Groups;

namespace Backend.Api.DTOs.Groups;

public sealed class CreateGroupRequest : IValidatableObject
{
    [Required(ErrorMessage = "Имя не может быть пустым")]
    public string Name { get; init; } = null!;

    [Required(AllowEmptyStrings = true,
        ErrorMessage = "Описание группы должно быть указано")]
    public string Description { get; init; } = null!;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Name is not null && Name.Trim().Length > Group.MaxNameLength)
        {
            yield return new ValidationResult(
                $"Максимальная длина {Group.MaxNameLength} символов",
                new[] { nameof(Name) });
        }

        if (Description is not null && Description.Trim().Length > Group.MaxDescriptionLength)
        {
            yield return new ValidationResult(
                $"Максимальная длина {Group.MaxDescriptionLength} символов",
                new[] { nameof(Description) });
        }
    }
}