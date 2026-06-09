using System;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Hangfire;
using Hangfire.PostgreSql;
using HTruyen.Domain.Interfaces;
using HTruyen.Infrastructure.Persistence;
using HTruyen.Infrastructure.Services;
using HTruyen.Infrastructure.Hubs;
using HTruyen.Infrastructure.Jobs;
using HTruyen.Application.Features;
using HTruyen.Api.Middleware;

var builder = WebApplication.CreateBuilder(args);

// 1. Connection strings
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? 
    "Server=(localdb)\\mssqllocaldb;Database=HTruyenDb;Trusted_Connection=True;MultipleActiveResultSets=true";

var redisConnectionString = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";

// 2. Add services to the container
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSignalR();
builder.Services.AddMemoryCache();

// 3. Eager load DB Context
builder.Services.AddDbContext<HTruyenDbContext>(options =>
    options.UseNpgsql(connectionString));

// 4. Redis Distributed Cache
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnectionString;
    options.InstanceName = "HTruyen_";
});

// 5. MediatR
builder.Services.AddMediatR(cfg => 
    cfg.RegisterServicesFromAssembly(typeof(AuthHandlers).Assembly));

// 6. HTTP Clients
builder.Services.AddHttpClient<IMangaProvider, MangaProvider>();
builder.Services.AddHttpClient("ImageProxy");

// 7. Core Dependency Injection registrations
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddSingleton<ICacheService, CacheService>();
builder.Services.AddScoped<IBackgroundJobService, BackgroundJobService>();
builder.Services.AddScoped<MangaJobs>();
builder.Services.AddHostedService<HTruyen.Api.Services.CacheWarmingService>();

// 8. Authentication & JWT
var jwtSecret = builder.Configuration["JwtSettings:Secret"] ?? "DefaultSuperSecretKeyForHTruyen2026Security";
var jwtIssuer = builder.Configuration["JwtSettings:Issuer"] ?? "HTruyenServer";
var jwtAudience = builder.Configuration["JwtSettings:Audience"] ?? "HTruyenClients";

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
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
        ClockSkew = TimeSpan.Zero
    };

    // Read token from query string for SignalR connections
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/notificationHub"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

// 9. Hangfire
builder.Services.AddHangfire(config => config
    .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
    .UseSimpleAssemblyNameTypeSerializer()
    .UseRecommendedSerializerSettings()
    .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(connectionString)));
builder.Services.AddHangfireServer();

// 10. CORS setup for Vue 3 client
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? 
    new[] { "http://localhost:5173", "http://127.0.0.1:5173" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowVueClient", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials(); // Required for SignalR
    });
});

// 11. Swagger Config with JWT Support
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "HTruyen API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// 12. HTTP Pipeline configurations
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "HTruyen API v1"));
}

app.UseCors("AllowVueClient");
app.UseAuthentication();
app.UseAuthorization();

// 13. Map endpoints
app.MapControllers();
app.MapHub<NotificationHub>("/notificationHub");

// 14. Hangfire Dashboard
app.UseHangfireDashboard("/hangfire", new DashboardOptions
{
    // In production, configure authorization logic for hangfire dashboard
    Authorization = Array.Empty<Hangfire.Dashboard.IDashboardAuthorizationFilter>()
});

// 15. Recurring Background Jobs registration
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    
    // 1. Tự động chạy Migration và Seed dữ liệu
    try
    {
        var context = services.GetRequiredService<HTruyenDbContext>();
        
        // Chạy migration tự động nếu có
        if (context.Database.GetPendingMigrations().Any())
        {
            context.Database.Migrate();
        }
        else
        {
            context.Database.EnsureCreated(); // Fallback nếu chưa tạo DB
        }
        
        await DbSeeder.SeedAsync(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Đã xảy ra lỗi khi tự động chạy Migration hoặc Seed Database.");
    }

    // 2. Đăng ký Recurring Jobs
    var recurringJobManager = services.GetRequiredService<IRecurringJobManager>();
    
    // Quét chapter mới mỗi 10 phút
    recurringJobManager.AddOrUpdate<MangaJobs>(
        "scan-new-chapters",
        job => job.UpdateChapterJobAsync(),
        "*/10 * * * *");

    // Tính toán thống kê mỗi đêm lúc 00:00
    recurringJobManager.AddOrUpdate<MangaJobs>(
        "calculate-daily-stats",
        job => job.CalculateDailyStatsJobAsync(),
        Cron.Daily());

    // Dọn dẹp dữ liệu cũ mỗi Chủ Nhật lúc 00:00
    recurringJobManager.AddOrUpdate<MangaJobs>(
        "cleanup-expired-tokens",
        job => job.CleanupSystemDataJobAsync(),
        Cron.Weekly());
}

app.Run();
