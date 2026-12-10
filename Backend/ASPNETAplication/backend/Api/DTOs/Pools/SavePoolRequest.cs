using System.ComponentModel.DataAnnotations;
using Backend.Domain.Entities.Pools;

namespace Backend.Api.DTOs.Pools;

public sealed class SavePoolRequest : IValidatableObject
{
    [Required(ErrorMessage = "Имя не может быть пустым")]
    public string Name { get; init; } = null!;

    [Required(AllowEmptyStrings = true, ErrorMessage = "Описание пулла должно быть указано")]
    public string Description { get; init; } = null!;

    [Required(ErrorMessage = "Необходимо указать теги")]
    [MaxLength(10, ErrorMessage = "Слишком много тегов (максимум 10)")]
    public int[] TagsId { get; init; } = null!;

    [Required(ErrorMessage = "Необходимо указать задачи")]
    public int[] MyProblemsId { get; init; } = null!;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Name is not null && Name.Trim().Length > Pool.MaxNameLength)
            yield return new ValidationResult(
                $"Максимальная длина {Pool.MaxNameLength} символов", new[] { nameof(Name) });
        
        if (Description is not null && Description.Trim().Length > Pool.MaxDescriptionLength)
            yield return new ValidationResult(
                $"Максимальная длина {Pool.MaxDescriptionLength} символов", new[] { nameof(Description) });

        if (TagsId is not null)
        {
            if (TagsId.Any(id => id <= 0))
                yield return new ValidationResult("Тег не найден", new[] { nameof(TagsId) });

            if (TagsId.Distinct().Count() != TagsId.Length)
                yield return new ValidationResult("Теги не должны повторяться", new[] { nameof(TagsId) });
        }

        if (MyProblemsId is not null)
        {
            if (MyProblemsId.Any(id => id <= 0))
                yield return new ValidationResult(
                    "Id задачи должен быть положительным числом", new[] { nameof(MyProblemsId) });

            if (MyProblemsId.Distinct().Count() != MyProblemsId.Length)
                yield return new ValidationResult("Задачи не могут повторяться", new[] { nameof(MyProblemsId) });
        }
    }
}
