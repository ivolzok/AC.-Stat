using System.Text.Json;
using System.Text.RegularExpressions;
using Backend.Api.DTOs.Common;
using Backend.Api.DTOs.Groups;
using Backend.Application.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Backend.Api.Errors;

internal static class ApiErrorFactory
{
    private const string ValidationTitle = "Ошибка валидации";

    internal static ApiErrorResponse FromException(RequestException exception)
    {
        var status = exception.Error switch
        {
            RequestError.Validation => StatusCodes.Status400BadRequest,
            RequestError.Unauthorized => StatusCodes.Status401Unauthorized,
            RequestError.Forbidden => StatusCodes.Status403Forbidden,
            RequestError.NotFound => StatusCodes.Status404NotFound,
            RequestError.Conflict => StatusCodes.Status409Conflict,
            RequestError.Gone => StatusCodes.Status410Gone,
            RequestError.TooManyRequests => StatusCodes.Status429TooManyRequests,
            RequestError.ServiceUnavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError
        };

        if (status == StatusCodes.Status500InternalServerError)
            return FromStatusCode(status);

        var field = NormalizeKey(exception.Field);
        var title = exception.Title ??
            (exception.Error == RequestError.Validation && field != "$"
                ? ValidationTitle
                : exception.Message);

        return Create(status, title, new[] { (field, exception.Message) });
    }

    internal static ApiErrorResponse FromModelState(ActionContext context)
    {
        var errors = new List<(string Field, string Message)>();
        var bodyParameters = context.ActionDescriptor.Parameters
            .Where(parameter => parameter.BindingInfo?.BindingSource == BindingSource.Body)
            .Select(parameter => parameter.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var isInvitationRequest = context.ActionDescriptor.Parameters.Any(parameter =>
            parameter.ParameterType == typeof(JoinGroupRequest) ||
            parameter.ParameterType == typeof(ResolveInvitationRequest));

        var hasOtherErrors = context.ModelState.Any(entry =>
            !bodyParameters.Contains(entry.Key) && entry.Value.Errors.Count > 0);

        foreach (var entry in context.ModelState)
        {
            if (hasOtherErrors && bodyParameters.Contains(entry.Key))
                continue;

            var field = bodyParameters.Contains(entry.Key) ? "$" : NormalizeKey(entry.Key);

            foreach (var error in entry.Value.Errors)
            {
                var message = error.Exception is not null || string.IsNullOrWhiteSpace(error.ErrorMessage)
                    ? "Некорректное значение или формат запроса"
                    : error.ErrorMessage;
                
                if (isInvitationRequest && field == "link")
                    errors.Add(("$", "Некорректная инвайт-ссылка"));
                else
                    errors.Add((field, message));
            }
        }

        if (errors.Count == 0)
            errors.Add(("$", "Некорректный запрос"));

        var title = isInvitationRequest && errors.All(error =>
            error.Field == "$" && error.Message == "Некорректная инвайт-ссылка")
            ? "Некорректная инвайт-ссылка"
            : ValidationTitle;

        return Create(StatusCodes.Status400BadRequest, title, errors);
    }

    internal static ApiErrorResponse FromStatusCode(int status)
    {
        var (title, message) = status switch
        {
            StatusCodes.Status400BadRequest => (ValidationTitle, "Некорректный запрос"),
            StatusCodes.Status401Unauthorized => ("Требуется авторизация", "Требуется авторизация"),
            StatusCodes.Status403Forbidden => ("Недостаточно прав", "Недостаточно прав"),
            StatusCodes.Status404NotFound => ("Ресурс не найден", "Ресурс не найден"),
            StatusCodes.Status405MethodNotAllowed => ("Метод не поддерживается", "Метод не поддерживается"),
            StatusCodes.Status409Conflict => ("Конфликт изменения данных",
                "Данные были изменены другим запросом. Обновите страницу и повторите операцию"),
            StatusCodes.Status410Gone => ("Ресурс недоступен", "Ресурс недоступен"),
            StatusCodes.Status413PayloadTooLarge => ("Слишком большой запрос", "Слишком большой запрос"),
            StatusCodes.Status415UnsupportedMediaType => ("Неподдерживаемый формат запроса", "Неподдерживаемый формат запроса"),
            StatusCodes.Status429TooManyRequests => ("Слишком много запросов", "Повторите запрос позже"),
            StatusCodes.Status503ServiceUnavailable => ("Сервис недоступен", "Сервис недоступен. Попробуйте позже"),
            _ when status >= 500 => ("Внутренняя ошибка сервера", "Произошла внутренняя ошибка сервера. Попробуйте позже"),
            _ => ("Ошибка запроса", "Не удалось выполнить запрос")
        };

        return Create(status, title, new[] { ("$", message) });
    }

    internal static ApiErrorResponse Create(
        int status, string title, IEnumerable<(string Field, string Message)> errors)
    {
        var normalizedErrors = errors
            .GroupBy(error => NormalizeKey(error.Field), StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.Message).Distinct(StringComparer.Ordinal).ToArray(),
                StringComparer.Ordinal);

        return new ApiErrorResponse(title, status, normalizedErrors);
    }

    private static string NormalizeKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return "$";

        key = key.Trim();

        if (key.StartsWith('$'))
            key = key[1..].TrimStart('.');

        key = Regex.Replace(key, @"\[\d+\]", string.Empty);

        var parts = key.Split('.', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0
            ? "$"
            : string.Join(".", parts.Select(JsonNamingPolicy.CamelCase.ConvertName));
    }
}
