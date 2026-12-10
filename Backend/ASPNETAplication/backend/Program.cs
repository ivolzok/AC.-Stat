using Backend.Api.Errors;
using Backend.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using Backend.Application.Interfaces.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.AllowInputFormatterExceptionMessages = false;
    })
    .ConfigureApiBehaviorOptions(options =>
    {
        options.SuppressMapClientErrors = true;
        options.InvalidModelStateResponseFactory = context =>
            new JsonResult(ApiErrorFactory.FromModelState(context))
            {
                StatusCode = StatusCodes.Status400BadRequest
            };
    });

var app = builder.Build();

app.UseExceptionHandler(new ExceptionHandlerOptions
{
    ExceptionHandler = Backend.Api.Errors.ExceptionHandler.HandleAsync,
    AllowStatusCode404Response = true
});

app.UseStatusCodePages(async context =>
{
    var httpContext = context.HttpContext;
    var error = ApiErrorFactory.FromStatusCode(httpContext.Response.StatusCode);
    await httpContext.Response.WriteAsJsonAsync(error, httpContext.RequestAborted);
});

// 2. Middleware для маршрутизации (обязательно до MapControllers)
app.UseRouting();

// 3. Middleware для авторизации (если нужна)
// app.UseAuthorization();

// 4. Маппинг контроллеров на эндпоинты
app.MapControllers();

app.Run();