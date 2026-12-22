using System.Globalization;
using System.Security.Claims;
using System.Text;
using DVLD.API.Swagger;
using DVLD.Business.Interfaces;
using DVLD.Business.Options;
using DVLD.Business.Services;
using DVLD.Data.Context;
using DVLD.Data.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

namespace DVLD.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddDvldServices(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddDbContext<DvldDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IActivityLogRepository, ActivityLogRepository>();
        services.AddScoped<IActivityLogQueryRepository, ActivityLogRepository>();
        services.AddScoped<IActivityHistoryService, ActivityHistoryService>();
        services.AddScoped<IPersonRepository, PersonRepository>();
        services.AddScoped<IPersonService, PersonService>();
        services.AddScoped<IPersonDocumentRepository, PersonDocumentRepository>();
        services.AddScoped<IPersonDocumentService, PersonDocumentService>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<IApplicationRepository, ApplicationRepository>();
        services.AddScoped<IApplicationService, ApplicationService>();
        services.AddScoped<IApplicationTypeRepository, ApplicationTypeRepository>();
        services.AddScoped<IApplicationTypeService, ApplicationTypeService>();
        services.AddScoped<ILocalLicenseApplicationRepository, LocalLicenseApplicationRepository>();
        services.AddScoped<ILocalLicenseApplicationService, LocalLicenseApplicationService>();
        services.AddScoped<ILicenseRepository, LicenseRepository>();
        services.AddScoped<ILicenseService, LicenseService>();
        services.AddScoped<IDriverRepository, DriverRepository>();
        services.AddScoped<IDriverService, DriverService>();
        services.AddScoped<ILicenseClassRepository, LicenseClassRepository>();
        services.AddScoped<ILicenseClassService, LicenseClassService>();
        services.AddScoped<ITestTypeRepository, TestTypeRepository>();
        services.AddScoped<ITestTypeService, TestTypeService>();
        services.AddScoped<ITestAppointmentRepository, TestAppointmentRepository>();
        services.AddScoped<ITestAppointmentService, TestAppointmentService>();
        services.AddScoped<ITestRepository, TestRepository>();
        services.AddScoped<ITestService, TestService>();
        services.AddScoped<IDetentionRepository, DetentionRepository>();
        services.AddScoped<IDetentionService, DetentionService>();
        services.AddScoped<IInternationalLicenseRepository, InternationalLicenseRepository>();
        services.AddScoped<IInternationalLicenseService, InternationalLicenseService>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddSingleton(TimeProvider.System);

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => !string.IsNullOrWhiteSpace(options.SigningKey) &&
                Encoding.UTF8.GetByteCount(options.SigningKey) >= 32,
                "Jwt:SigningKey must contain at least 32 UTF-8 bytes. Set Jwt__SigningKey in the environment.")
            .ValidateOnStart();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;
                bearer.MapInboundClaims = false;
                bearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    RequireSignedTokens = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
                    ValidAlgorithms = new[] { SecurityAlgorithms.HmacSha256 },
                    NameClaimType = "unique_name",
                    RoleClaimType = ClaimTypes.Role,
                    ClockSkew = TimeSpan.Zero
                };
                bearer.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async context =>
                    {
                        var subject = context.Principal?.FindFirst("sub")?.Value;
                        if (!int.TryParse(subject, NumberStyles.None, CultureInfo.InvariantCulture, out var userId))
                        {
                            context.Fail("Invalid user.");
                            return;
                        }

                        var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                        var user = await users.GetByIdAsync(userId, context.HttpContext.RequestAborted);
                        if (user is null || !user.IsActive)
                        {
                            context.Fail("Invalid user.");
                        }
                    }
                };
            });
        services.AddAuthorization();

        return services;
    }

    public static IServiceCollection AddDvldSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo { Title = "DVLD API", Version = "v1" });
            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                Description = "Paste the accessToken returned by POST /api/auth/login."
            });
            options.OperationFilter<AuthorizeOperationFilter>();
        });
        return services;
    }
}
