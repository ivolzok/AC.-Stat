using System.ComponentModel.DataAnnotations;

namespace Backend.Api.DTOs.Contests;

public sealed class ContestPoolRequest : IValidatableObject
{
    [Required(ErrorMessage = "Обязательное поле")]
    [Range(1, int.MaxValue, ErrorMessage = "Id пулла должен быть положительным числом")]
    public int? Id { get; init; }

    [Required(ErrorMessage = "Обязательное поле")]
    [MinLength(1, ErrorMessage = "Контест должен содержать хотя бы одну задачу")]
    public ContestProblemPointsRequest?[] Problems { get; init; } = null!;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Problems is null)
            yield break;

        if (Problems.Any(problem => problem is null))
            yield return new ValidationResult(
                "Задача не может быть null", new[] { nameof(Problems) });

        var ids = new HashSet<int>();

        foreach (var problem in Problems)
        {
            if (problem?.MyProblemId is int id && !ids.Add(id))
            {
                yield return new ValidationResult(
                    "Задачи не могут повторяться", new[] { nameof(Problems) });
                yield break;
            }
        }
    }
}
