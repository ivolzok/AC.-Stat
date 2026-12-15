using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Problems;

public sealed class UpdateMyProblemRequest
{
    [Required(ErrorMessage = "Необходимо указать теги")]
    [MaxLength(10, ErrorMessage = "Слишком много тегов (максимум 10)")]
    public int[] TagsId { get; init; } = null!;

    [Required(ErrorMessage = "Необходимо указать оценку")]
    [Range(0, 1000, ErrorMessage = "Оценка должна быть в диапазоне от 0 до 1000")]
    public int? Rate { get; init; }
}
