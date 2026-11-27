using Backend.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllers();

var app = builder.Build();

// 2. Middleware для маршрутизации (обязательно до MapControllers)
app.UseRouting();

// 3. Middleware для авторизации (если нужна)
// app.UseAuthorization();

// 4. Маппинг контроллеров на эндпоинты
app.MapControllers();

app.Run();