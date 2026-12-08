using Backend.Application.Contests.DTOs;
using Backend.Application.Exceptions;
using Backend.Domain.Entities.Contests;

namespace Backend.Application.Contests.Commands;

internal static class ContestCommandValidation
{
    internal static void ValidateDetails(string name, string description, DateTime startsAt, DateTime endsAt)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new RequestException(RequestError.Validation, "Имя обязательно");

        if (name.Trim().Length > Contest.MaxNameLength)
            throw new RequestException(RequestError.Validation,
                $"Максимальная длина {Contest.MaxNameLength} символов");

        if (description is null)
            throw new RequestException(RequestError.Validation, "Описание контеста должно быть указано");

        if (description.Length > Contest.MaxDescriptionLength)
            throw new RequestException(RequestError.Validation,
                $"Максимальная длина {Contest.MaxDescriptionLength} символов");

        if (startsAt.Kind != DateTimeKind.Utc || endsAt.Kind != DateTimeKind.Utc)
            throw new RequestException(RequestError.Validation, "Даты контеста должны быть указаны в UTC");

        if (endsAt <= startsAt)
            throw new RequestException(RequestError.Validation, "Дата окончания должна быть позже даты начала");
    }

    internal static void ValidateProblems(IReadOnlyList<ContestProblemPointsDto> problems)
    {
        if (problems is null || problems.Count == 0)
            throw new RequestException(RequestError.Validation, "Контест должен содержать хотя бы одну задачу");

        var problemIds = new HashSet<int>();

        foreach (var problem in problems)
        {
            if (problem is null || problem.MyProblemId <= 0)
                throw new RequestException(RequestError.Validation, "Id задачи должен быть положительным числом");

            if (!problemIds.Add(problem.MyProblemId))
                throw new RequestException(RequestError.Validation, "Задачи не могут повторяться");

            if (problem.Points < ContestProblem.MinPoints || problem.Points > ContestProblem.MaxPoints)
                throw new RequestException(RequestError.Validation,
                    $"Формат ввода: целое число от {ContestProblem.MinPoints} до {ContestProblem.MaxPoints}");
        }
    }
}
