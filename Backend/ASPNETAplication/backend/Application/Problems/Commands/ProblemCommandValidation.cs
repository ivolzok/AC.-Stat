using Backend.Application.Exceptions;
using Backend.Domain.Entities.Problems;

namespace Backend.Application.Problems.Commands;

internal static class ProblemCommandValidation
{
    internal static void ValidateLink(string link)
    {
        if (string.IsNullOrWhiteSpace(link) || link.Length > Problem.MaxLinkLength)
            throw new RequestException(RequestError.Validation, 
                "Некорректная ссылка", field: "link");
    }

    internal static void ValidateRate(int rate)
    {
        if (rate < MyProblem.MinRate || rate > MyProblem.MaxRate)
            throw new RequestException(
                RequestError.Validation, 
                $"Оценка должна быть в диапазоне от {MyProblem.MinRate} до {MyProblem.MaxRate}", field: "rate");
    }

    internal static void ValidateTags(IReadOnlyList<int> tagsId, bool requireAtLeastOne)
    {
        if (tagsId is null)
            throw new RequestException(RequestError.Validation, 
                "Необходимо указать теги", field: "tagsId");

        if (requireAtLeastOne && tagsId.Count == 0)
            throw new RequestException(RequestError.Validation, 
                "Необходимо выбрать хотя бы один тег", field: "tagsId");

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
}