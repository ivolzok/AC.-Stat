using Backend.Application.Contests.DTOs;
using Backend.Application.Exceptions;
using Backend.Domain.Entities.Contests;

namespace Backend.Application.Contests.Commands;

internal static class ContestCommandValidation
{
    internal static void ValidateDetails(string name, string description, DateTime startsAt, DateTime endsAt)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new RequestException(RequestError.Validation, "Имя обязательно", field: "name");

        if (name.Length > Contest.MaxNameLength)
            throw new RequestException(RequestError.Validation,
                $"Максимальная длина {Contest.MaxNameLength} символов", field: "name");

        if (description is null)
            throw new RequestException(RequestError.Validation, 
                "Описание контеста должно быть указано", field: "description");

        if (description.Length > Contest.MaxDescriptionLength)
            throw new RequestException(RequestError.Validation,
                $"Максимальная длина {Contest.MaxDescriptionLength} символов", field: "description");

        if (startsAt.Kind != DateTimeKind.Utc || endsAt.Kind != DateTimeKind.Utc)
            throw new RequestException(RequestError.Validation, "Даты контеста должны быть указаны в UTC",
                field: startsAt.Kind != DateTimeKind.Utc ? "startsAt" : "endsAt");

        if (endsAt <= startsAt)
            throw new RequestException(RequestError.Validation, 
                "Дата окончания должна быть позже даты начала", field: "endsAt");
    }

    internal static void ValidateProblems(IReadOnlyList<ContestProblemPointsDto> problems)
    {
        if (problems is null || problems.Count == 0)
            throw new RequestException(RequestError.Validation, 
                "Контест должен содержать хотя бы одну задачу", field: "pool.problems");

        var problemIds = new HashSet<int>();

        foreach (var problem in problems)
        {
            if (problem is null || problem.MyProblemId <= 0)
                throw new RequestException(RequestError.Validation, 
                    "Id задачи должен быть положительным числом", field: "pool.problems.myProblemId");

            if (!problemIds.Add(problem.MyProblemId))
                throw new RequestException(RequestError.Validation, 
                    "Задачи не могут повторяться", field: "pool.problems");

            if (problem.Points < ContestProblem.MinPoints || problem.Points > ContestProblem.MaxPoints)
                throw new RequestException(RequestError.Validation,
                    $"Формат ввода: целое число от {ContestProblem.MinPoints} до {ContestProblem.MaxPoints}", 
                    field: "pool.problems.points");
        }
    }
}
