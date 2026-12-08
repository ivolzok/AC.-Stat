using System.ComponentModel.DataAnnotations;
using Backend.Domain.Entities.Contests;

namespace Backend.Api.DTOs.Contests;

public abstract class ContestDetailsRequest : IValidatableObject
{
    [Required(ErrorMessage = "Имя обязательно")]
    public string Name { get; init; } = null!;

    [Required(AllowEmptyStrings = true, ErrorMessage = "Описание контеста должно быть указано")]
    public string Description { get; init; } = null!;

    [Required(ErrorMessage = "Необходимо указать дату начала контеста")]
    public DateTime? StartsAt { get; init; }

    [Required(ErrorMessage = "Необходимо указать дату окончания контеста")]
    public DateTime? EndsAt { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Name is not null && Name.Trim().Length > Contest.MaxNameLength)
            yield return new ValidationResult(
                $"Максимальная длина {Contest.MaxNameLength} символов", new[] { nameof(Name) });

        if (Description is not null && Description.Trim().Length > Contest.MaxDescriptionLength)
            yield return new ValidationResult(
                $"Максимальная длина {Contest.MaxDescriptionLength} символов", new[] { nameof(Description) });

        if (StartsAt is DateTime startsAt && startsAt.Kind != DateTimeKind.Utc)
            yield return new ValidationResult(
                "Дата начала должна быть указана в UTC (суффикс Z)", new[] { nameof(StartsAt) });

        if (EndsAt is DateTime endsAt && endsAt.Kind != DateTimeKind.Utc)
            yield return new ValidationResult(
                "Дата окончания должна быть указана в UTC (суффикс Z)", new[] { nameof(EndsAt) });

        if (StartsAt is DateTime start && EndsAt is DateTime end &&
            start.Kind == DateTimeKind.Utc && end.Kind == DateTimeKind.Utc &&
            end <= start)
        {
            yield return new ValidationResult(
                "Дата окончания должна быть позже даты начала", new[] { nameof(EndsAt) });
        }
    }
}
