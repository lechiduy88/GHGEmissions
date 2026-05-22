using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Core.Configuration;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Repositories;
using GHGEmissions.Infrastructure.Services;
using GHGEmissions.Application.Services;
using GHGEmissions.API.Middleware;
using GHGEmissions.Application.Mappings;
using FluentValidation;
using FluentValidation.AspNetCore;
using Mapster;

var builder = WebApplication.CreateBuilder(args);

// Register Mapster mapping profiles (global, registered once at startup)
MappingProfile.RegisterMappings();
builder.Services.AddSingleton(TypeAdapterConfig.GlobalSettings);

// Load environment variables from .env file if it exists (for local development)
var envFilePath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
if (File.Exists(envFilePath))
{
    foreach (var line in File.ReadAllLines(envFilePath))
    {
        if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
            continue;

        var parts = line.Split('=', 2, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 2)
        {
            Environment.SetEnvironmentVariable(parts[0].Trim(), parts[1].Trim());
        }
    }
}

// Helper method to get configuration value with environment variable override
string GetConfigValue(string key, string? fallbackValue = null)
{
    // Try environment variable first (replace : with __ for nested keys)
    var envKey = key.Replace(":", "__");
    var envValue = Environment.GetEnvironmentVariable(envKey);
    if (!string.IsNullOrEmpty(envValue))
        return envValue;

    // Fall back to appsettings.json
    var configValue = builder.Configuration[key];
    if (!string.IsNullOrEmpty(configValue))
        return configValue;

    // Use fallback if provided
    if (fallbackValue != null)
        return fallbackValue;

    throw new InvalidOperationException($"Configuration key '{key}' is not set in environment variables or appsettings.json");
}

// Build connection strings with environment variable support
string BuildConnectionString(string template, Dictionary<string, string> replacements)
{
    var result = template;
    foreach (var kvp in replacements)
    {
        result = result.Replace($"{{{kvp.Key}}}", kvp.Value);
    }
    return result;
}

// Add services to the container.
builder.Services.AddControllers();

// Add FluentValidation
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<GHGEmissions.Application.Validators.CreateActivityDtoValidator>();

// Configure JwtSettings from appsettings.json
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("Jwt"));

// Build connection strings with environment variable support
var defaultConnectionTemplate = builder.Configuration.GetConnectionString("DefaultConnection") 
    ?? "Server=tcp:{DB_SERVER},1433;Database={DB_NAME};User Id={DB_USER};Password={DB_PASSWORD};Encrypt=false;TrustServerCertificate=true;Connection Timeout=30;MultipleActiveResultSets=true;";

var defaultConnection = BuildConnectionString(defaultConnectionTemplate, new Dictionary<string, string>
{
    { "DB_SERVER", GetConfigValue("DB_SERVER", "192.168.20.7") },
    { "DB_NAME", GetConfigValue("DB_NAME", "GHGEmissions2") },
    { "DB_USER", GetConfigValue("DB_USER", "sa") },
    { "DB_PASSWORD", GetConfigValue("DB_PASSWORD", "") }
});

// Build ERP connection string
var erpConnectionTemplate = builder.Configuration.GetConnectionString("ERPConnect")
    ?? "Server={ERP_SERVER};Database={ERP_DATABASE};User Id={ERP_USER};Password={ERP_PASSWORD};TrustServerCertificate=true;Connection Timeout=30;";

var erpConnection = BuildConnectionString(erpConnectionTemplate, new Dictionary<string, string>
{
    { "ERP_SERVER", GetConfigValue("ERP_SERVER", "192.168.20.201") },
    { "ERP_DATABASE", GetConfigValue("ERP_DATABASE", "TEST2024") },
    { "ERP_USER", GetConfigValue("ERP_USER", "query") },
    { "ERP_PASSWORD", GetConfigValue("ERP_PASSWORD", "") }
});

// Update configuration with built connection strings
builder.Configuration["ConnectionStrings:DefaultConnection"] = defaultConnection;
builder.Configuration["ConnectionStrings:ERPConnect"] = erpConnection;

// Configure DbContext
if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(defaultConnection));
}

// Register DbContext interface
builder.Services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<ApplicationDbContext>());

// Register Repositories
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IFuelRepository, FuelRepository>();
builder.Services.AddScoped<IActivityRepository, ActivityRepository>();
builder.Services.AddScoped<IEmissionCategoryRepository, EmissionCategoryRepository>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();

// Register Services
builder.Services.AddScoped<IPasswordHasherService, PasswordHasherService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();

builder.Services.AddScoped<IChartService, ChartService>();

// Register new ERP Sync Services
builder.Services.AddScoped<IEmissionCalculationService, EmissionCalculationService>();
builder.Services.AddScoped<IERPSyncService, ERPSyncService>();

// Register Strategy Pattern for Emission Calculations
builder.Services.AddScoped<GHGEmissions.Application.Strategies.EmissionCalculationStrategyFactory>();

// Register User Management Service
builder.Services.AddScoped<UserManagementService>();

// Add Memory Cache
builder.Services.AddMemoryCache();

// Add Response Compression
builder.Services.AddResponseCompression(options =>
{
    options.EnableForHttps = true;
});

// Configure CORS with environment variable support
var corsOriginsConfig = GetConfigValue("CORS_ALLOWED_ORIGINS", 
    "http://localhost:5173,http://localhost:5188,http://localhost:5198");

var allowedOrigins = corsOriginsConfig
    .Split(',', StringSplitOptions.RemoveEmptyEntries)
    .Select(o => o.Trim())
    .ToArray();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var jwtSettings = builder.Configuration.GetSection("Jwt");
var secretKey = GetConfigValue("JWT_SECRET_KEY", jwtSettings["Key"]);

if (string.IsNullOrEmpty(secretKey) || secretKey.Length < 32)
{
    throw new InvalidOperationException("JWT Secret Key must be at least 32 characters long. Set JWT_SECRET_KEY environment variable or Jwt:Key in appsettings.json");
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.SaveToken = true;
    options.RequireHttpsMetadata = builder.Environment.IsProduction(); // Enforce HTTPS in production
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings["Issuer"],
        ValidAudience = jwtSettings["Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey)),
        ClockSkew = TimeSpan.Zero // Remove default 5 minute tolerance
    };
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Register Swashbuckle Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "GHG Emissions Management API",
        Version = "v1",
        Description = "API cho hệ thống quản lý phát thải khí nhà kính (GHG)"
    });

    // Configure JWT authentication in Swagger
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    options.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });

    // Set the comments path for the Swagger JSON and UI.
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "GHG Emissions API v1");
    options.RoutePrefix = "swagger"; // Access at /swagger
});

// Add global exception handling middleware (must be early in the pipeline)
app.UseGlobalExceptionHandling();

// Use response compression
app.UseResponseCompression();

// Enable CORS
app.UseCors("AllowFrontend");

// Enable serving static files from wwwroot
app.UseStaticFiles();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// Add audit logging middleware after authentication/authorization
app.UseAuditLogging();

app.MapControllers();

app.Run();

// Expose Program class for integration tests (WebApplicationFactory<Program>)
public partial class Program { }
