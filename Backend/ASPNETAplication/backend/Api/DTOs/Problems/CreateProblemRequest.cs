using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Problems;

public sealed class CreateProblemRequest : IValidatableObject
{
    [Required(ErrorMessage = "Некорректная ссылка")]
    public string Link { get; init; } = null!;

    [Required(ErrorMessage = "Необходимо указать теги")]
    [MinLength(1, ErrorMessage = "Необходимо выбрать хотя бы один тег")]
    [MaxLength(10, ErrorMessage = "Слишком много тегов (максимум 10)")]
    public int[] TagsId { get; init; } = null!;

    [Required(ErrorMessage = "Необходимо указать оценку")]
    [Range(0, 1000, ErrorMessage = "Оценка должна быть в диапазоне от 0 до 1000")]
    public int? Rate { get; init; }
    
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Link is not null && Link.Trim().Length > 2048)
        {
            yield return new ValidationResult("Некорректная ссылка", new[] { nameof(Link) });
        }
    }
}
