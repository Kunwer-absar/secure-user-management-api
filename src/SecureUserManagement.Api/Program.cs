using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi.Models;
using SecureUserManagement.Api.Authorization;
using SecureUserManagement.Api.Middleware;
using SecureUserManagement.Api.Services;
using SecureUserManagement.Application.Abstractions;
using SecureUserManagement.Application.Services;
using SecureUserManagement.Infrastructure;
using SecureUserManagement.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddEnvironmentVariables();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuthContext, HttpAuthContext>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<IAuthorizationHandler, ActiveAccountHandler>();
builder.Services.AddScoped<IAuthorizationHandler, CurrentRoleHandler>();
builder.Services.AddAuthorization(o =>
{
    // Secure by default: any future endpoint requires authentication unless it is
    // deliberately marked with [AllowAnonymous].
    o.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
    o.AddPolicy(
        "ActiveAccount",
        p => p.RequireAuthenticatedUser().AddRequirements(new ActiveAccountRequirement())
    );
    o.AddPolicy(
        "ManageUsers",
        p =>
            p.RequireAuthenticatedUser()
                .AddRequirements(
                    new CurrentRoleRequirement(
                        SecureUserManagement.Domain.Enums.RoleName.Administrator
                    )
                )
    );
    o.AddPolicy(
        "ReviewUsers",
        p =>
            p.RequireAuthenticatedUser()
                .AddRequirements(
                    new CurrentRoleRequirement(
                        SecureUserManagement.Domain.Enums.RoleName.Administrator,
                        SecureUserManagement.Domain.Enums.RoleName.DataReviewer
                    )
                )
    );
    o.AddPolicy(
        "DeveloperAccess",
        p =>
            p.RequireAuthenticatedUser()
                .AddRequirements(
                    new CurrentRoleRequirement(
                        SecureUserManagement.Domain.Enums.RoleName.Administrator,
                        SecureUserManagement.Domain.Enums.RoleName.Developer
                    )
                )
    );
    o.AddPolicy(
        "ReviewerAccess",
        p =>
            p.RequireAuthenticatedUser()
                .AddRequirements(
                    new CurrentRoleRequirement(
                        SecureUserManagement.Domain.Enums.RoleName.Administrator,
                        SecureUserManagement.Domain.Enums.RoleName.DataReviewer
                    )
                )
    );
    o.AddPolicy(
        "ReadAccess",
        p =>
            p.RequireAuthenticatedUser()
                .AddRequirements(
                    new CurrentRoleRequirement(
                        SecureUserManagement.Domain.Enums.RoleName.Administrator,
                        SecureUserManagement.Domain.Enums.RoleName.Developer,
                        SecureUserManagement.Domain.Enums.RoleName.DataReviewer,
                        SecureUserManagement.Domain.Enums.RoleName.Viewer
                    )
                )
    );
});
builder.Services.AddRateLimiter(o =>
    o.AddFixedWindowLimiter(
        "auth",
        x =>
        {
            x.PermitLimit = 10;
            x.Window = TimeSpan.FromMinutes(1);
            x.QueueLimit = 0;
        }
    )
);
builder
    .Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(o =>
        o.InvalidModelStateResponseFactory = ctx =>
        {
            var pd = new ValidationProblemDetails(ctx.ModelState)
            {
                Status = 400,
                Title = "Validation failed",
                Instance = ctx.HttpContext.Request.Path,
            };
            return new BadRequestObjectResult(pd);
        }
    );
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc(
        "v1",
        new OpenApiInfo
        {
            Title = "Regional Infrastructure Intelligence Demo API",
            Version = "v1",
            Description =
                "Fictional technical-assessment API demonstrating secure user accounts, token authentication, and database-backed role enforcement.",
        }
    );
    c.AddSecurityDefinition(
        "Bearer",
        new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "JWT access token",
        }
    );
    c.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference
                    {
                        Type = ReferenceType.SecurityScheme,
                        Id = "Bearer",
                    },
                },
                Array.Empty<string>()
            },
        }
    );
});
var app = builder.Build();
app.UseMiddleware<ExceptionMiddleware>();
app.UseRateLimiter();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync();
}
app.Run();

public partial class Program { }
