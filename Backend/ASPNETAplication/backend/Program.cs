using Backend.Api.Errors;
using Backend.Application.Interfaces.Repositories;
using Backend.Application.Interfaces.Repositories.Users;
using Backend.Application.Interfaces.Repositories.Solutions;
using Backend.Application.Interfaces.Repositories.Groups;
using Backend.Application.Interfaces.Repositories.Tags;
using Backend.Application.Interfaces.Repositories.Problems;
using Backend.Application.Interfaces.Repositories.Pools;
using Backend.Application.Interfaces.Repositories.Contests;
using Backend.Infrastructure.Data;
using Backend.Infrastructure.Repositories.Users;
using Backend.Infrastructure.Repositories.Solutions;
using Backend.Infrastructure.Repositories.Groups;
using Backend.Infrastructure.Repositories.Tags;
using Backend.Infrastructure.Repositories.Problems;
using Backend.Infrastructure.Repositories.Pools;
using Backend.Infrastructure.Repositories.Contests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserLinkRepository, UserLinkRepository>();
builder.Services.AddScoped<IPendingRegistrationRepository, PendingRegistrationRepository>();
builder.Services.AddScoped<ISolutionRepository, SolutionRepository>();
builder.Services.AddScoped<IGroupMemberRepository, GroupMemberRepository>();
builder.Services.AddScoped<IGroupRepository, GroupRepository>();
builder.Services.AddScoped<IInvitationRepository, InvitationRepository>();
builder.Services.AddScoped<ITagRepository, TagRepository>();
builder.Services.AddScoped<IMyProblemRepository, MyProblemRepository>();
builder.Services.AddScoped<IProblemRepository, ProblemRepository>();
builder.Services.AddScoped<ITagToMyProblemRepository, TagToMyProblemRepository>();
builder.Services.AddScoped<ITagToProblemRepository, TagToProblemRepository>();
builder.Services.AddScoped<IMyProblemToPoolRepository, MyProblemToPoolRepository>();
builder.Services.AddScoped<IPoolRepository, PoolRepository>();
builder.Services.AddScoped<ITagToPoolRepository, TagToPoolRepository>();
builder.Services.AddScoped<IContestProblemRepository, ContestProblemRepository>();
builder.Services.AddScoped<IContestRepository, ContestRepository>();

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

