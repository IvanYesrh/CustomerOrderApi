using CustomerOrderApi.Data;
using CustomerOrderApi.Hubs;                       // ← ЛАБА 8
using CustomerOrderApi.Middleware;
using CustomerOrderApi.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Reflection;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Конфигурация сервисов
builder.Services.AddControllers();
builder.Services.AddSignalR();                     // ← ЛАБА 8: включаем SignalR
builder.Services.AddDirectoryBrowser();            // ← ЛАБА 8: для статической страницы чата
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddEndpointsApiExplorer();

// Настройка Swagger
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Customer Order API",
        Version = "v1",
        Description = "API для управления клиентами и заказами с поддержкой JWT-аутентификации",
        Contact = new OpenApiContact
        {
            Name = "Разработчик API",
            Email = "developer@example.com"
        }
    });

    // Подключение XML-комментариев
    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    options.IncludeXmlComments(xmlPath);

    // Настройка авторизации в Swagger
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        In = ParameterLocation.Header,
        Description = "Введите JWT-токен в формате: Bearer {токен}",
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
    });
});

// Настройка Identity
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequiredLength = 6;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Регистрация внешнего API
builder.Services.AddHttpClient("CurrencyClient", client =>
{
    client.BaseAddress = new Uri("https://api.exchangerate-api.com/v4/latest/");
});
builder.Services.AddScoped<CurrencyService>();

// Регистрация фонового сервиса
builder.Services.AddMemoryCache();
builder.Services.AddHostedService<CurrencyBackgroundService>();

// JWT Configuration
var jwtSettings = builder.Configuration.GetSection("Jwt");
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings["Key"]!)),
        ClockSkew = TimeSpan.FromMinutes(1)
    };
    options.Events = new JwtBearerEvents
    {
        OnAuthenticationFailed = context =>
        {
            Console.WriteLine($"\n🔥 ОШИБКА АУТЕНТИФИКАЦИИ: {context.Exception}");
            Console.WriteLine($"Токен: {context.Request.Headers["Authorization"]}\n");
            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            var email = context.Principal?.FindFirstValue(ClaimTypes.Email);
            var roles = context.Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value);
            Console.WriteLine($"\n✔ УСПЕШНАЯ АУТЕНТИФИКАЦИЯ: {email}");
            Console.WriteLine($"Роли: {string.Join(", ", roles ?? Enumerable.Empty<string>())}\n");
            return Task.CompletedTask;
        },
        OnMessageReceived = context =>
        {
            Console.WriteLine($"\nℹ ПОЛУЧЕН ЗАПРОС: {context.Request.Path}");
            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddControllers(options =>
{
    options.Filters.Add<ValidateModelAttribute>();
});

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("fixed", opt =>
    {
        opt.PermitLimit = 5;
        opt.Window = TimeSpan.FromSeconds(10);
    });
});



var app = builder.Build();

// Создание ролей и администратора при старте
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var dbContext = services.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();

    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<IdentityUser>>();

    var roles = new[] { "Admin", "User" };
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            await roleManager.CreateAsync(new IdentityRole(role));
        }
    }

    var adminEmail = "admin@example.com";
    var admin = await userManager.FindByEmailAsync(adminEmail);
    if (admin == null)
    {
        admin = new IdentityUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            EmailConfirmed = true
        };
        var result = await userManager.CreateAsync(admin, "Admin123!");
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(admin, "Admin");
        }
    }
}

// === Регистрация middleware-компонентов ===

// 1. Обработка ошибок — должно быть первым
app.UseMiddleware<ErrorHandlingMiddleware>();

// 2. Логирование запросов
app.UseMiddleware<LoggingMiddleware>();

// 3. Измерение времени выполнения
app.UseMiddleware<TimingMiddleware>();

// Swagger (только в режиме разработки)
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();                              // ← ЛАБА 8: раздача файлов из wwwroot

// === Настройка маршрутизации ===
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// === Подключение конечных точек (контроллеры и тестовый endpoint) ===
app.UseEndpoints(endpoints =>
{
    endpoints.MapControllers();
    endpoints.MapHub<ChatHub>("/chatHub");         // ← ЛАБА 8: адрес чата
    endpoints.MapGet("/status", () => Results.Ok(new { status = "API is running" }));

    // Логирование маршрутов (опционально)
    Console.WriteLine("Зарегистрированные маршруты:");
    foreach (var endpoint in endpoints.DataSources.SelectMany(ds => ds.Endpoints))
    {
        Console.WriteLine(endpoint.DisplayName);
    }
});

app.UseExceptionHandler("/error");

app.Map("/error", (HttpContext context) =>
{
    var feature = context.Features.Get<IExceptionHandlerFeature>();
    return Results.Problem(detail: feature?.Error.Message);
});

app.UseRateLimiter();

app.Run();