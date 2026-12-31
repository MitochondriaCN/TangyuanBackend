using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;
using TangyuanBackend.Authorization;
using TangyuanBackend.Infra;
using TangyuanBackend.Models;
using TangyuanBackend.Options;
using TangyuanBackend.Services.Auth;
using TangyuanBackend.Services.Category;
using TangyuanBackend.Services.Comment;
using TangyuanBackend.Services.Image;
using TangyuanBackend.Services.Notification;
using TangyuanBackend.Services.PhiloTaxis;
using TangyuanBackend.Services.Post;
using TangyuanBackend.Services.Search;
using TangyuanBackend.Services.Setting;
using TangyuanBackend.Services.Social;
using TangyuanBackend.Services.User;

namespace TangyuanBackend;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Serverless PORT binding
        var port = Environment.GetEnvironmentVariable("PORT");
        if (!string.IsNullOrWhiteSpace(port)
            && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
        {
            builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
        }

        // DB
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                               ?? throw new InvalidOperationException("缺少连接字符串 ConnectionStrings:DefaultConnection。");

        if (builder.Environment.IsDevelopment())
            builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        else
            builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        // Options
        builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
        builder.Services.Configure<ImageStorageOptions>(
            builder.Configuration.GetSection(ImageStorageOptions.SectionName));
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        // Storage
        var storageProvider = builder.Configuration
            .GetSection(ImageStorageOptions.SectionName)
            .Get<ImageStorageOptions>()?
            .Provider ?? "Local";

        if (string.Equals(storageProvider, "R2", StringComparison.OrdinalIgnoreCase)
            || string.Equals(storageProvider, "S3", StringComparison.OrdinalIgnoreCase))
        {
            builder.Services.AddSingleton<IImageStorage, R2ImageStorage>();
        }
        else
        {
            builder.Services.AddSingleton<IImageStorage, LocalImageStorage>();
        }

        // Services
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, HttpContextCurrentUser>();
        builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        builder.Services.AddScoped<ISettingsService, JsonSettingsService>();
        builder.Services.AddScoped<IAuthService, MailPasswordAuthService>();
        builder.Services.AddScoped<ICapabilityService, CapabilityService>();
        builder.Services.AddScoped<IUserService, UserService>();
        builder.Services.AddScoped<ICategoryService, CategoryService>();
        builder.Services.AddScoped<IPostService, PostService>();
        builder.Services.AddScoped<IPhiloTaxisService, PhiloTaxisService>();
        builder.Services.AddScoped<ICommentService, CommentService>();
        builder.Services.AddScoped<ISocialService, SocialService>();
        builder.Services.AddScoped<INotificationService, NotificationService>();
        builder.Services.AddScoped<ISearchService, SearchService>();
        builder.Services.AddScoped<IImageService, ImageService>();

        // JWT
        var jwt = builder.Configuration
                      .GetSection(JwtOptions.SectionName)
                      .Get<JwtOptions>()
                  ?? throw new InvalidOperationException("缺少 Jwt 配置。");

        var isMigrateOnly = args.Contains("--migrate", StringComparer.OrdinalIgnoreCase);
        if (!isMigrateOnly
            && (string.IsNullOrWhiteSpace(jwt.Issuer)
                || string.IsNullOrWhiteSpace(jwt.Audience)
                || Encoding.UTF8.GetByteCount(jwt.Secret) < 32
                || jwt.AccessTokenMinutes <= 0))
        {
            throw new InvalidOperationException(
                "Jwt 配置无效：需提供 Issuer、Audience、至少 32 字节的 Secret 和正数 AccessTokenMinutes。");
        }

        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,

                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,

                    RoleClaimType = "role",
                    NameClaimType = JwtRegisteredClaimNames.Sub,

                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(
                        Encoding.UTF8.GetBytes(string.IsNullOrEmpty(jwt.Secret)
                            ? new string('0', 32)
                            : jwt.Secret)),

                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],

                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });

        // Authorization Policies
        builder.Services.AddAuthorization(options =>
        {
            options.AddPolicy(Policies.Moderator, policy => policy
                .RequireRole(nameof(UserRole.Moderator), nameof(UserRole.Admin)));
            options.AddPolicy(Policies.Admin, policy => policy
                .RequireRole(nameof(UserRole.Admin)));
        });

        // Controllers
        builder.Services.AddControllers();

        // CORS
        var corsOrigins = builder.Configuration
            .GetSection(CorsOptions.SectionName)
            .Get<CorsOptions>()?
            .AllowedOrigins ?? [];
        if (corsOrigins.Length == 0)
        {
            var rawOrigins = builder.Configuration[$"{CorsOptions.SectionName}:AllowedOrigins"];
            if (!string.IsNullOrWhiteSpace(rawOrigins))
            {
                corsOrigins = rawOrigins.Split([',', ';'],
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            }
        }

        corsOrigins = corsOrigins
            .Select(origin => origin.Trim().TrimEnd('/'))
            .Where(origin => !string.IsNullOrWhiteSpace(origin))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (corsOrigins.Length > 0)
        {
            builder.Services.AddCors(options =>
            {
                options.AddDefaultPolicy(policy =>
                {
                    if (corsOrigins.Contains("*"))
                        policy.AllowAnyOrigin();
                    else
                        policy.WithOrigins(corsOrigins);

                    policy.AllowAnyHeader().AllowAnyMethod();
                });
            });
        }

        // Rate Limiting
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.AddPolicy(RateLimitPolicies.ImageUpload, httpContext =>
                RateLimitPartition.GetSlidingWindowLimiter(
                    partitionKey: httpContext.User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                                  ?? httpContext.Connection.RemoteIpAddress?.ToString()
                                  ?? "anonymous",
                    factory: _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 5,
                        QueueLimit = 0
                    }));

            options.AddPolicy(RateLimitPolicies.Auth, httpContext =>
                RateLimitPartition.GetSlidingWindowLimiter(
                    partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                    factory: _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1),
                        SegmentsPerWindow = 4,
                        QueueLimit = 0
                    }));

            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.HttpContext.Response.ContentType = "application/problem+json";
                await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Title = "请求过于频繁，请稍后重试。"
                }, cancellationToken);
            };
        });

        // OpenAPI
        builder.Services.AddOpenApi();
        builder.Services.AddOpenApi("v1-3.1", options =>
        {
            options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;
            options.ShouldInclude = description => description.GroupName is null or "v1";
        });

        var app = builder.Build();

        // DB Initialization / CLI Migration Mode
        if (isMigrateOnly)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (app.Environment.IsDevelopment())
                await db.Database.EnsureCreatedAsync();
            else
                await db.Database.MigrateAsync();

            return;
        }

        var autoMigrateOnStartup = builder.Configuration.GetValue("Database:AutoMigrateOnStartup", true);
        if (autoMigrateOnStartup)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            if (app.Environment.IsDevelopment())
                await db.Database.EnsureCreatedAsync();
            else
                await db.Database.MigrateAsync();
        }

        // Middlewares
        app.UseForwardedHeaders();

        app.MapOpenApi();
        if (app.Environment.IsDevelopment())
            app.MapScalarApiReference();

        var httpsRedirectionEnabled = builder.Configuration.GetValue(
            "HttpsRedirection:Enabled",
            app.Environment.IsDevelopment());
        if (httpsRedirectionEnabled)
            app.UseHttpsRedirection();

        if (corsOrigins.Length > 0)
            app.UseCors();

        app.UseAuthentication();
        app.UseAuthorization();
        app.UseRateLimiter();

        app.MapControllers();

        await app.RunAsync();
    }
}
