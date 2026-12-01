using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using MedicineFinder.Core.Interfaces;
using MedicineFinder.Infrastructure.Data;
using MedicineFinder.Infrastructure.Services;

namespace MedicineFinder.API.Extensions;

public static class ServiceCollectionExtensions
{
    public const string PerIpRateLimitPolicy = "per-ip";

    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=localhost;Database=MedicineFinder;Trusted_Connection=True;TrustServerCertificate=True;";

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null)
            )
        );

        services.AddSingleton<JwtService>();
        services.AddSingleton<IEncryptionService, AesEncryptionService>();
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IMedicineService, MedicineService>();
        services.AddScoped<IPharmacyService, PharmacyService>();
        services.AddScoped<IReservationService, ReservationService>();
        services.AddScoped<ILocationService, LocationService>();
        services.AddScoped<IWaitlistService, WaitlistService>();
        services.AddScoped<IUserReportService, UserReportService>();

        return services;
    }

    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var jwtSecret = configuration["Jwt:Secret"] ?? "change-me-in-production-32chars!!";

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"] ?? "MedicineFinder",
                    ValidAudience = configuration["Jwt:Audience"] ?? "MedicineFinder",
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret))
                };

                // Enforce server-side session revocation on logout (SESSION table)
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var patientIdClaim = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                        if (!int.TryParse(patientIdClaim, out var patientId))
                        {
                            context.Fail("Invalid patient identity claim.");
                            return;
                        }

                        var authHeader = context.Request.Headers.Authorization.ToString();
                        var rawToken = authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                            ? authHeader["Bearer ".Length..].Trim()
                            : string.Empty;

                        if (string.IsNullOrEmpty(rawToken))
                        {
                            context.Fail("Missing bearer token.");
                            return;
                        }

                        var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                        var sessionActive = await db.Sessions
                            .AsNoTracking()
                            .AnyAsync(s =>
                                s.PatientId == patientId &&
                                s.JwtToken == rawToken &&
                                s.ExpiresAt > DateTime.UtcNow
                            );

                        if (!sessionActive)
                        {
                            context.Fail("Session has been revoked or expired.");
                        }
                    }
                };
            });

        services.AddAuthorization();
        return services;
    }

    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        // Matches SystemArchitecture.pdf §2.1: 10 req/sec/IP
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                context.HttpContext.Response.ContentType = "application/json";
                var payload = JsonSerializer.Serialize(new
                {
                    error = "Too many requests. Rate limit is 10 requests per second."
                });
                await context.HttpContext.Response.WriteAsync(payload, cancellationToken);
            };

            options.AddPolicy(PerIpRateLimitPolicy, httpContext =>
            {
                var remoteIp = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: remoteIp,
                    factory: _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromSeconds(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0
                    }
                );
            });
        });

        return services;
    }

    public static IServiceCollection AddSwaggerDocs(this IServiceCollection services)
    {
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "MedicineFinder API",
                Version = "v1",
                Description = "API for searching medicines, pharmacies, reservations, waitlists, alternatives, and reports."
            });

            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header. Example: \"Bearer {token}\"",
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
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                    },
                    Array.Empty<string>()
                }
            });
        });

        return services;
    }
}
