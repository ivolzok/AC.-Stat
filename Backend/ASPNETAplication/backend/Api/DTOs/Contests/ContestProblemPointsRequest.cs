using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Contests;

public sealed class ContestProblemPointsRequest
{
    [Required(ErrorMessage = "Обязательное поле")]
    [Range(1, int.MaxValue, ErrorMessage = "Id задачи должен быть положительным числом")]
    public int? MyProblemId { get; init; }

    [Required(ErrorMessage = "Обязательное поле")]
    [Range(1, 100, ErrorMessage = "Формат ввода: целое число от 1 до 100")]
    public int? Points { get; init; }
}
