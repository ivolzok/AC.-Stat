using Backend.Application.Exceptions;
using Backend.Domain.Entities.Pools;

namespace Backend.Application.Pools.Commands;

internal static class PoolCommandValidation
{
    internal static void ValidateDetails(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new RequestException(RequestError.Validation, 
                "Имя пулла не может быть пустым", field: "name");

        if (name.Length > Pool.MaxNameLength)
            throw new RequestException(RequestError.Validation,
                $"Максимальная длина имени {Pool.MaxNameLength} символов", field: "name");

        if (description is null)
            throw new RequestException(RequestError.Validation, 
                "Описание пулла должно быть указано", field: "description");

        if (description.Length > Pool.MaxDescriptionLength)
            throw new RequestException(RequestError.Validation,
                $"Максимальная длина описания {Pool.MaxDescriptionLength} символов", field: "description");
    }

    internal static void ValidateTags(IReadOnlyList<int> tagsId)
    {
        if (tagsId is null)
            throw new RequestException(RequestError.Validation, 
                "Необходимо указать теги", field: "tagsId");

        if (tagsId.Count > 10)
            throw new RequestException(RequestError.Validation, 
                "Слишком много тегов (максимум 10)", field: "tagsId");

        if (tagsId.Any(id => id <= 0))
            throw new RequestException(RequestError.Validation, 
                "Тег не найден", field: "tagsId");

        if (tagsId.Distinct().Count() != tagsId.Count)
            throw new RequestException(RequestError.Validation, 
                "Теги не должны повторяться", field: "tagsId");
    }

    internal static void ValidateMyProblems(IReadOnlyList<int> myProblemsId)
    {
        if (myProblemsId is null)
            throw new RequestException(RequestError.Validation, 
                "Необходимо указать задачи", field: "myProblemsId");

        if (myProblemsId.Any(id => id <= 0))
            throw new RequestException(RequestError.Validation, 
                "Id задачи должен быть положительным числом", field: "myProblemsId");

        if (myProblemsId.Distinct().Count() != myProblemsId.Count)
            throw new RequestException(RequestError.Validation, 
                "Задачи не могут повторяться", field: "myProblemsId");
    }
}
