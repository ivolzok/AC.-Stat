using Backend.Api.Errors;
using Backend.Api.Swagger;
using Backend.Application.Interfaces.Parsers;
using Backend.Infrastructure.ExternalServices;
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
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Threading.RateLimiting;
using Backend.Application.Interfaces.Services;
using Backend.Application.Services;
using Backend.Infrastructure.Services;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using Backend.Application.Interfaces.Repositories.Metrics;
using Backend.Domain.Enums;
using Backend.Infrastructure.Repositories.Metrics;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

ConfigureLogging(builder.Logging);

AddDatabase(builder.Services, builder.Configuration);
AddRepositories(builder.Services);
AddServices(builder.Services, builder.Configuration);
AddMediator(builder.Services);
AddJwtAuthentication(builder.Services, builder.Configuration);
AddRateLimiting(builder.Services);
AddControllers(builder.Services);

if (builder.Environment.IsDevelopment())
    AddSwagger(builder.Services);

var app = builder.Build();

UseErrorHandling(app);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "AC Stats API v1"));
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

static void ConfigureLogging(ILoggingBuilder logging)
{
    logging.ClearProviders();
    logging.AddSimpleConsole(options =>
    {
        options.TimestampFormat = "yyyy-MM-dd HH:mm:ss 'UTC' ";
        options.UseUtcTimestamp = true;
        options.SingleLine = true;
        options.IncludeScopes = false;
        options.ColorBehavior = Microsoft.Extensions.Logging.Console.LoggerColorBehavior.Disabled;
    });
}

static void AddMediator(IServiceCollection services)
{
    services.AddMediatR(configuration =>
        configuration.RegisterServicesFromAssembly(typeof(Program).Assembly));
}

static void AddDatabase(IServiceCollection services, IConfiguration configuration)
{
    var connectionString = DatabaseConnectionString.Build(configuration);

    services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString));

    services.AddScoped<IUnitOfWork, UnitOfWork>();
}

static void AddRepositories(IServiceCollection services)
{
    // Authentication & Users
    services.AddScoped<IUserRepository, UserRepository>();
    services.AddScoped<IUserLinkRepository, UserLinkRepository>();
    services.AddScoped<IPendingRegistrationRepository, PendingRegistrationRepository>();

    // Groups & Members
    services.AddScoped<IGroupMemberRepository, GroupMemberRepository>();
    services.AddScoped<IGroupRepository, GroupRepository>();
    services.AddScoped<IInvitationRepository, InvitationRepository>();

    // Problems & MyProblems
    services.AddScoped<IMyProblemRepository, MyProblemRepository>();
    services.AddScoped<IProblemRepository, ProblemRepository>();
    services.AddScoped<ITagToMyProblemRepository, TagToMyProblemRepository>();
    services.AddScoped<ITagToProblemRepository, TagToProblemRepository>();

    // Tags
    services.AddScoped<ITagRepository, TagRepository>();

    // Pools
    services.AddScoped<IMyProblemToPoolRepository, MyProblemToPoolRepository>();
    services.AddScoped<IPoolRepository, PoolRepository>();
    services.AddScoped<ITagToPoolRepository, TagToPoolRepository>();

    // Contests
    services.AddScoped<IContestProblemRepository, ContestProblemRepository>();
    services.AddScoped<IContestRepository, ContestRepository>();

    // Solutions & Results
    services.AddScoped<ISolutionRepository, SolutionRepository>();

    // Metrics
    services.AddScoped<IMetricsRepository, MetricsRepository>();
}

static void AddServices(IServiceCollection services, IConfiguration configuration)
{
    services.AddSingleton<IPasswordHasher, PasswordHasher>();
    AddConfirmationCodeService(services, configuration);
    AddEmailService(services, configuration);
    AddInvitationLinkService(services, configuration);

    services.AddSingleton<IProblemLinkService, ProblemLinkService>();
    services.AddSingleton<IProblemRateService, ProblemRateService>();
    
    AddProblemParsers(services);
    AddPlatformClients(services);
    services.AddScoped<SolutionSynchronizationService>();
    services.AddHostedService<SolutionSynchronizationBackgroundService>();
    services.AddHostedService<PendingRegistrationCleanupBackgroundService>();
}

static void AddProblemParsers(IServiceCollection services)
{
    services.AddHttpClient<TimusProblemParser>(client =>
        client.Timeout = TimeSpan.FromSeconds(30))
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false
        });

    services.AddHttpClient<AcmpProblemParser>(client =>
        client.Timeout = TimeSpan.FromSeconds(30))
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false
        });

    services.AddTransient<IProblemStatementParserFactory, ProblemStatementParserFactory>();
}

static void AddPlatformClients(IServiceCollection services)
{
    const string clientName = "PlatformSubmissions";

    services.AddHttpClient(clientName, client =>
            client.Timeout = TimeSpan.FromSeconds(30))
        .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false
        });

    services.AddKeyedSingleton<IPlatformClient>(
        PlatformType.Timus.ToString(), (provider, _) =>
            new TimusClient(provider.GetRequiredService<IHttpClientFactory>(), clientName,
                provider.GetRequiredService<ILogger<TimusClient>>()));

    services.AddKeyedSingleton<IPlatformClient>(
        PlatformType.Acmp.ToString(), (provider, _) =>
            new AcmpClient(provider.GetRequiredService<IHttpClientFactory>(), clientName,
                provider.GetRequiredService<ILogger<AcmpClient>>()));

    services.AddTransient<IPlatformClientFactory>(provider =>
        new PlatformClientFactory((IKeyedServiceProvider)provider));
}

static void AddConfirmationCodeService(IServiceCollection services, IConfiguration configuration)
{
    var confirmationCodeSecret = configuration["ConfirmationCode:Secret"];
    if (string.IsNullOrWhiteSpace(confirmationCodeSecret))
        throw new InvalidOperationException("ConfirmationCode:Secret is not configured.");

    byte[] confirmationCodeKey;
    try
    {
        confirmationCodeKey = Convert.FromBase64String(confirmationCodeSecret);
    }
    catch (FormatException ex)
    {
        throw new InvalidOperationException("ConfirmationCode:Secret must be a valid Base64 string.", ex);
    }

    if (confirmationCodeKey.Length < 32)
        throw new InvalidOperationException("ConfirmationCode:Secret must contain at least 32 bytes after Base64 decoding.");

    services.AddSingleton<IConfirmationCodeService>(
        new ConfirmationCodeService(confirmationCodeKey));
}

static void AddEmailService(IServiceCollection services, IConfiguration configuration)
{
    var section = configuration.GetSection("Email");
    var host = section["Host"];
    var username = section["Username"];
    var password = section["Password"];
    var senderEmail = section["SenderEmail"];
    var senderName = section["SenderName"] ?? "AC Stats";

    if (string.IsNullOrWhiteSpace(host))
        throw new InvalidOperationException("Email:Host is not configured.");

    if (!int.TryParse(section["Port"], out var port) || port < 1 || port > 65535)
        throw new InvalidOperationException("Email:Port must be between 1 and 65535.");

    if (string.IsNullOrWhiteSpace(username))
        throw new InvalidOperationException("Email:Username is not configured.");

    if (string.IsNullOrWhiteSpace(password))
        throw new InvalidOperationException("Email:Password is not configured.");

    if (string.IsNullOrWhiteSpace(senderEmail) ||
        !MimeKit.MailboxAddress.TryParse(senderEmail, out _))
        throw new InvalidOperationException("Email:SenderEmail must be a valid email address.");

    if (!bool.TryParse(section["UseSslOnConnect"], out var useSslOnConnect))
        throw new InvalidOperationException("Email:UseSslOnConnect must be true or false.");

    var settings = new EmailSettings
    {
        Host = host,
        Port = port,
        Username = username,
        Password = password,
        SenderEmail = senderEmail,
        SenderName = senderName,
        UseSslOnConnect = useSslOnConnect
    };

    services.AddSingleton(settings);
    services.AddSingleton<IEmailService, EmailService>();
}

static void AddInvitationLinkService(IServiceCollection services, IConfiguration configuration)
{
    var address = configuration["Frontend:Address"];

    if (string.IsNullOrWhiteSpace(address))
        throw new InvalidOperationException("Frontend:Address is not configured.");

    services.AddSingleton<IInvitationLinkService>(
        new InvitationLinkService(address));
}

static void AddJwtAuthentication(IServiceCollection services, IConfiguration configuration)
{
    var secret = configuration["Jwt:Secret"];
    if (string.IsNullOrWhiteSpace(secret))
        throw new InvalidOperationException("Jwt:Secret is not configured.");

    byte[] key;
    try
    {
        key = Convert.FromBase64String(secret);
    }
    catch (FormatException ex)
    {
        throw new InvalidOperationException("Jwt:Secret must be a valid Base64 string.", ex);
    }

    if (key.Length < 32)
        throw new InvalidOperationException("Jwt:Secret must contain at least 32 bytes after Base64 decoding.");

    var issuer = configuration["Jwt:Issuer"];
    if (string.IsNullOrWhiteSpace(issuer))
        throw new InvalidOperationException("Jwt:Issuer is not configured.");

    var audience = configuration["Jwt:Audience"];
    if (string.IsNullOrWhiteSpace(audience))
        throw new InvalidOperationException("Jwt:Audience is not configured.");

    if (!int.TryParse(configuration["Jwt:LifetimeHours"], NumberStyles.None,
            CultureInfo.InvariantCulture, out var lifetimeHours) || lifetimeHours <= 0)
        throw new InvalidOperationException("Jwt:LifetimeHours must be a positive integer.");

    services.AddSingleton<IJwtTokenService>(
        new JwtTokenService(key, issuer, audience, lifetimeHours));

    services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.IncludeErrorDetails = false;

            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateLifetime = true,
                RequireExpirationTime = true,
                RequireSignedTokens = true,
                ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                ClockSkew = TimeSpan.Zero
            };

            options.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    var subject = context.Principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
                    if (!int.TryParse(subject, NumberStyles.None, CultureInfo.InvariantCulture,
                            out var userId) || userId <= 0)
                    {
                        context.Fail("Invalid subject claim.");
                    }

                    return Task.CompletedTask;
                }
            };
        });

    services.AddAuthorization();
}

static void AddRateLimiting(IServiceCollection services)
{
    services.AddSingleton<PartitionedRateLimiter<string>>(provider =>
        PartitionedRateLimiter.Create<string, string>(email =>
            RateLimitPartition.GetFixedWindowLimiter(email, _ =>
                new FixedWindowRateLimiterOptions
                {
                    PermitLimit = 5,
                    Window = TimeSpan.FromSeconds(60),
                    QueueLimit = 0,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    AutoReplenishment = true
                })));
}

static void AddSwagger(IServiceCollection services)
{
    services.AddEndpointsApiExplorer();
    services.AddSwaggerGen(options =>
    {
        options.SwaggerDoc("v1", new OpenApiInfo
        {
            Title = "AC Stats API",
            Version = "v1"
        });

        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Введите JWT без префикса Bearer."
        });

        options.OperationFilter<BearerSecurityOperationFilter>();
    });
}

static void AddControllers(IServiceCollection services)
{
    services.AddControllers()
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
}

static void UseErrorHandling(WebApplication app)
{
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
}