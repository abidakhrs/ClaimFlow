using System.Text;
using System.Text.Json.Serialization;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Interfaces;
using ClaimFlow.Api.Messaging;
using ClaimFlow.Api;
using ClaimFlow.Api.Middleware;
using ClaimFlow.Api.Models.Entities;
using ClaimFlow.Api.Services;
using ClaimFlow.Api.Storage;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
{
    connectionString = "Host=localhost;Port=5432;Database=claimflow;Username=claimflow;Password=claimflow";
}

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    if (builder.Environment.IsDevelopment() || builder.Environment.IsEnvironment("Testing"))
    {
        jwtKey = "dev-only-insecure-signing-key-change-me-0123456789";
    }
    else
    {
        throw new InvalidOperationException("Jwt:Key must be configured via environment variables or user secrets.");
    }
}

builder.Services.AddOptions<JwtOptions>()
    .Configure<IConfiguration>((o, config) =>
    {
        o.Issuer = config["Jwt:Issuer"] ?? "ClaimFlow";
        o.Audience = config["Jwt:Audience"] ?? "ClaimFlow";
        o.Key = config["Jwt:Key"] ?? jwtKey;
        o.ExpiryMinutes = int.TryParse(config["Jwt:ExpiryMinutes"], out var m) ? m : 480;
    });

builder.Services.AddOptions<DatabaseSeederOptions>()
    .Configure<IConfiguration>((o, config) =>
    {
        o.Enabled = !string.Equals(config["Seed:Enabled"], "false", StringComparison.OrdinalIgnoreCase);
        var seedPassword = config["Seed:Password"];
        if (!string.IsNullOrWhiteSpace(seedPassword))
        {
            o.Password = seedPassword;
        }
    });

builder.Services.Configure<FileStorageOptions>(builder.Configuration.GetSection(FileStorageOptions.SectionName));
builder.Services.Configure<KafkaOptions>(builder.Configuration.GetSection(KafkaOptions.SectionName));

builder.Services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireDigit = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Resolve from IOptions so token creation and validation always use the same configured key,
        // including when the key is overridden (e.g. integration tests via WebApplicationFactory).
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var configured = context.HttpContext.RequestServices
                    .GetRequiredService<Microsoft.Extensions.Options.IOptions<JwtOptions>>().Value;
                context.Options.TokenValidationParameters.IssuerSigningKey =
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configured.Key));
                context.Options.TokenValidationParameters.ValidIssuer = configured.Issuer;
                context.Options.TokenValidationParameters.ValidAudience = configured.Audience;
                return Task.CompletedTask;
            }
        };
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"] ?? "ClaimFlow",
            ValidAudience = builder.Configuration["Jwt:Audience"] ?? "ClaimFlow",
            IssuerSigningKey = signingKey,
            ClockSkew = TimeSpan.FromMinutes(1),
            RoleClaimType = System.Security.Claims.ClaimTypes.Role,
            NameClaimType = System.Security.Claims.ClaimTypes.Name
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddHttpContextAccessor();

builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IDocumentService, DocumentService>();
builder.Services.AddScoped<IReportingService, ReportingService>();
builder.Services.AddSingleton<IFileStorage, LocalFileStorage>();
builder.Services.AddSingleton<IFileSignatureValidator, FileSignatureValidator>();
builder.Services.AddScoped<DatabaseSeeder>();

if (builder.Configuration.GetValue<bool>("Kafka:Enabled"))
{
    builder.Services.AddSingleton<IEventPublisher, KafkaEventPublisher>();
}
else
{
    builder.Services.AddSingleton<IEventPublisher, NullEventPublisher>();
}

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "http://localhost:4200" };
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ClaimFlow API",
        Version = "v1",
        Description = "Insurance claims management API. All monetary amounts are in Malaysian Ringgit (MYR)."
    });
    var scheme = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter the JWT access token.",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    options.AddSecurityDefinition("Bearer", scheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = Array.Empty<string>() });

    // Derive the server URL from the incoming request so "Try it out" (Scalar/Swagger) targets this
    // API's actual origin and port, rather than defaulting to http://localhost:80.
    options.DocumentFilter<RequestServerDocumentFilter>();
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseCors("Frontend");

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();

    // Scalar renders the OpenAPI document served by Swashbuckle. Scalar is used instead of
    // Swashbuckle's bundled Swagger UI, whose shipped bundle is version-inconsistent and cannot
    // render the document. The JSON itself is still served at /swagger/v1/swagger.json.
    app.MapScalarApiReference("/swagger", options => options
        .WithTitle("ClaimFlow API")
        .WithOpenApiRoutePattern("/swagger/v1/swagger.json"));
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "ok", service = "ClaimFlow.Api" })).AllowAnonymous();

if (app.Configuration.GetValue<bool?>("Database:MigrateOnStartup") ?? true)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
}

app.Run();

public partial class Program
{
}

