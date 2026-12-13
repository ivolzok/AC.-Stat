using Backend.Api.Errors;
using Backend.Application.Exceptions;
using Backend.Api.DTOs.Groups;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using NUnit.Framework;

namespace Tests.Api.Errors;

[TestFixture]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
internal sealed class ApiErrorFactoryTests
{
    [TestCase(RequestError.Validation, 400)]
    [TestCase(RequestError.Unauthorized, 401)]
    [TestCase(RequestError.Forbidden, 403)]
    [TestCase(RequestError.NotFound, 404)]
    [TestCase(RequestError.Conflict, 409)]
    [TestCase(RequestError.Gone, 410)]
    [TestCase(RequestError.TooManyRequests, 429)]
    [TestCase(RequestError.ServiceUnavailable, 503)]
    public void MapsRequestErrorStatus(RequestError error, int status)
    {
        var result = ApiErrorFactory.FromException(
            new RequestException(error, "detail", "$.Pool.Problems[12].Points", "title"));
        Assert.That(result.Status, Is.EqualTo(status));
        Assert.That(result.Title, Is.EqualTo("title"));
        Assert.That(result.Errors.Keys, Is.EqualTo(new[] { "pool.problems.points" }));
        Assert.That(result.Errors["pool.problems.points"], Is.EqualTo(new[] { "detail" }));
    }

    [TestCase(RequestError.Validation, "Name", "Ошибка валидации")]
    [TestCase(RequestError.Validation, null, "detail")]
    [TestCase(RequestError.Forbidden, "Name", "detail")]
    public void UsesCorrectDefaultTitle(RequestError error, string? field, string title)
    {
        var result = ApiErrorFactory.FromException(new RequestException(error, "detail", field));
        Assert.That(result.Title, Is.EqualTo(title));
    }

    [Test]
    public void HidesUnknownExceptionDetails()
    {
        var result = ApiErrorFactory.FromException(new RequestException((RequestError)99, "secret"));
        Assert.That(result.Status, Is.EqualTo(500));
        Assert.That(result.Title, Is.EqualTo("Внутренняя ошибка сервера"));
        Assert.That(result.Errors["$"].Single(), Does.Not.Contain("secret"));
    }

    [TestCase(400, "Ошибка валидации", "Некорректный запрос")]
    [TestCase(401, "Требуется авторизация", "Требуется авторизация")]
    [TestCase(403, "Недостаточно прав", "Недостаточно прав")]
    [TestCase(404, "Ресурс не найден", "Ресурс не найден")]
    [TestCase(405, "Метод не поддерживается", "Метод не поддерживается")]
    [TestCase(
        409,
        "Конфликт изменения данных",
        "Данные были изменены другим запросом. Обновите страницу и повторите операцию")]
    [TestCase(410, "Ресурс недоступен", "Ресурс недоступен")]
    [TestCase(413, "Слишком большой запрос", "Слишком большой запрос")]
    [TestCase(415, "Неподдерживаемый формат запроса", "Неподдерживаемый формат запроса")]
    [TestCase(429, "Слишком много запросов", "Повторите запрос позже")]
    [TestCase(503, "Сервис недоступен", "Сервис недоступен. Попробуйте позже")]
    [TestCase(500, "Внутренняя ошибка сервера", "Произошла внутренняя ошибка сервера. Попробуйте позже")]
    [TestCase(502, "Внутренняя ошибка сервера", "Произошла внутренняя ошибка сервера. Попробуйте позже")]
    [TestCase(418, "Ошибка запроса", "Не удалось выполнить запрос")]
    public void MapsHttpStatus(int status, string title, string message)
    {
        var result = ApiErrorFactory.FromStatusCode(status);
        Assert.That(result.Status, Is.EqualTo(status));
        Assert.That(result.Title, Is.EqualTo(title));
        Assert.That(result.Errors["$"], Is.EqualTo(new[] { message }));
    }

    [Test]
    public void NormalizesKeysAndDeduplicatesMessages()
    {
        var result = ApiErrorFactory.Create(
            400,
            "title",
            new[]
            {
                (" $.Pool.Problems[0].Points ", "one"),
                ("Pool.Problems[7].Points", "one"),
                ("pool.problems.points", "two"),
                ("$", "general"),
                (" ", "another")
            });
        Assert.That(result.Errors.Keys, Is.EquivalentTo(new[] { "pool.problems.points", "$" }));
        Assert.That(result.Errors["pool.problems.points"], Is.EqualTo(new[] { "one", "two" }));
        Assert.That(result.Errors["$"], Is.EqualTo(new[] { "general", "another" }));
    }

    private static ActionContext Context(Type bodyType)
    {
        var descriptor = new ActionDescriptor
        {
            Parameters = new List<ParameterDescriptor> { new()
            {
                Name = "request",
                ParameterType = bodyType,
                BindingInfo = new BindingInfo
                {
                    BindingSource = BindingSource.Body
                }
            } }
        };
        return new ActionContext(
            new DefaultHttpContext(),
            new RouteData(),
            descriptor,
            new ModelStateDictionary());
    }

    [Test]
    public void ModelStateDropsRedundantBodyErrorAndMasksException()
    {
        var context = Context(typeof(object));
        context.ModelState.AddModelError("request", "required");
        context.ModelState.AddModelError("$.Pool.Problems[0].Points", "bad points");
        context.ModelState.AddModelError("Pool.Problems[1].Points", "bad points");
        context.ModelState.AddModelError(
            "Rate",
            new InvalidOperationException("secret"),
            new EmptyModelMetadataProvider().GetMetadataForType(typeof(int)));
        var result = ApiErrorFactory.FromModelState(context);
        Assert.That(result.Status, Is.EqualTo(400));
        Assert.That(result.Errors.Keys, Is.EquivalentTo(new[] { "pool.problems.points", "rate" }));
        Assert.That(result.Errors["pool.problems.points"], Is.EqualTo(new[] { "bad points" }));
        Assert.That(result.Errors["rate"], Is.EqualTo(new[] { "Некорректное значение или формат запроса" }));
    }

    [TestCase(typeof(JoinGroupRequest))]
    [TestCase(typeof(ResolveInvitationRequest))]
    public void ModelStateHandlesInvitationLink(Type bodyType)
    {
        var context = Context(bodyType);
        context.ModelState.AddModelError("Link", "required");
        var result = ApiErrorFactory.FromModelState(context);
        Assert.That(result.Title, Is.EqualTo("Некорректная инвайт-ссылка"));
        Assert.That(result.Errors["$"], Is.EqualTo(new[] { "Некорректная инвайт-ссылка" }));
    }

    [TestCase(true, "required")]
    [TestCase(false, "Некорректный запрос")]
    public void ModelStateHandlesEmptyOrOnlyBodyErrors(bool bodyError, string expected)
    {
        var context = Context(typeof(object));
        if (bodyError)
            context.ModelState.AddModelError("request", "required");
        var result = ApiErrorFactory.FromModelState(context);
        Assert.That(result.Title, Is.EqualTo("Ошибка валидации"));
        Assert.That(result.Errors["$"], Is.EqualTo(new[] { expected }));
    }

    [Test]
    public void InvitationWithUnrelatedErrorUsesValidationTitle()
    {
        var context = Context(typeof(JoinGroupRequest));
        context.ModelState.AddModelError("Link", "required");
        context.ModelState.AddModelError("Other", "invalid");
        var result = ApiErrorFactory.FromModelState(context);
        Assert.That(result.Title, Is.EqualTo("Ошибка валидации"));
        Assert.That(result.Errors["$"], Is.EqualTo(new[] { "Некорректная инвайт-ссылка" }));
        Assert.That(result.Errors["other"], Is.EqualTo(new[] { "invalid" }));
    }

    [Test]
    public void OrdinaryLinkErrorIsNotInvitationError()
    {
        var context = Context(typeof(object));
        context.ModelState.AddModelError("Link", "bad link");
        var result = ApiErrorFactory.FromModelState(context);
        Assert.That(result.Title, Is.EqualTo("Ошибка валидации"));
        Assert.That(result.Errors.Keys, Is.EqualTo(new[] { "link" }));
        Assert.That(result.Errors["link"], Is.EqualTo(new[] { "bad link" }));
    }

}
