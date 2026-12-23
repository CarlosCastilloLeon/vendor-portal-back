using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using VendorPortal.Api.Configuration;
using VendorPortal.Api.Models;
using VendorPortal.Api.Repositories;
using VendorPortal.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Configuración tipada.
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));
builder.Services.Configure<DemoUserOptions>(builder.Configuration.GetSection(DemoUserOptions.SectionName));
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection(CorsOptions.SectionName));

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwtOptions.SigningKey) || jwtOptions.SigningKey.Length < 32)
{
    throw new InvalidOperationException(
        "Falta Jwt:SigningKey (mínimo 32 caracteres). En desarrollo configúrala " +
        "con user-secrets; en producción debe venir de la variable " +
        "de entorno Jwt__SigningKey o de un secreto. Nunca la pongas en el repo.");
}

builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<JwtTokenService>();
// Payment Extract: hoy datos semilla en memoria; mañana base de datos
// cambiando solo esta registración.
builder.Services.AddSingleton<IPaymentExtractRepository, InMemoryPaymentExtractRepository>();
builder.Services.AddScoped<PaymentExtractService>();
// User Requests (alta pública): hoy en memoria; mañana base de datos
// cambiando solo esta registración. El captcha es demo (código 1234)
// hasta conectar el proveedor real: ver DemoCaptchaValidator.
builder.Services.AddSingleton<IUserRequestRepository, InMemoryUserRequestRepository>();
builder.Services.AddScoped<DemoCaptchaValidator>();
builder.Services.AddScoped<UserRequestService>();
builder.Services.AddControllers();
// JSON malformado o tipos inválidos también responden con la forma
// común de error, no con el ProblemDetails por defecto. User-requests
// usa fields como objetos { field, code, message } (su contrato); el
// resto de la API usa fields como string[].
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var fieldNames = context.ModelState
            .Where(entry => entry.Value?.Errors.Count > 0)
            .Select(entry => NormalizeFieldName(entry.Key))
            .Distinct()
            .ToArray();
        if (fieldNames.Length == 0) fieldNames = ["body"];

        object payload = context.HttpContext.Request.Path.StartsWithSegments("/api/user-requests")
            ? new FieldErrorApiErrorResponse(
                StatusCodes.Status400BadRequest,
                new FieldErrorApiErrorDetail(
                    "VALIDATION_ERROR",
                    "Validation failed",
                    fieldNames
                        .Select(field => new ApiFieldError(
                            field, "INVALID_VALUE", "Invalid value"))
                        .ToArray()))
            : new ApiErrorResponse(
                StatusCodes.Status400BadRequest,
                new ApiErrorDetail(
                    "VALIDATION_ERROR",
                    "Datos de la petición inválidos.",
                    fieldNames));
        return new ObjectResult(payload) { StatusCode = StatusCodes.Status400BadRequest };
    };
});
builder.Services.AddOpenApi();

// CORS para el frontend local y el demo en Vercel (configurable en "Cors").
var corsOptions = builder.Configuration.GetSection(CorsOptions.SectionName).Get<CorsOptions>()
    ?? new CorsOptions();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(corsOptions.AllowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// Autenticación JWT Bearer: el frontend envía
// Authorization: Bearer <token> en cada petición a la API.
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
        };
        options.Events = new JwtBearerEvents
        {
            // Errores con la forma común de la API también en 401/403.
            OnChallenge = async context =>
            {
                context.HandleResponse();
                await WriteErrorAsync(
                    context.Response,
                    StatusCodes.Status401Unauthorized,
                    "UNAUTHORIZED",
                    "Token ausente, inválido o expirado.");
            },
            OnForbidden = async context =>
            {
                await WriteErrorAsync(
                    context.Response,
                    StatusCodes.Status403Forbidden,
                    "FORBIDDEN",
                    "El usuario no tiene permiso para esta operación.");
            },
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    // Documento OpenAPI en /openapi/v1.json (solo desarrollo).
    app.MapOpenApi();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

static async Task WriteErrorAsync(HttpResponse response, int status, string code, string message)
{
    response.StatusCode = status;
    response.ContentType = "application/json";
    var payload = new ApiErrorResponse(status, new ApiErrorDetail(code, message));
    await response.WriteAsync(JsonSerializer.Serialize(
        payload,
        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
}

static string NormalizeFieldName(string key)
{
    // Las claves de ModelState llegan como "$.email", "Email" o "".
    var name = key.Trim();
    if (name.StartsWith("$.", StringComparison.Ordinal)) name = name[2..];
    var lastDot = name.LastIndexOf('.');
    if (lastDot >= 0) name = name[(lastDot + 1)..];
    if (name.Length == 0 || name == "request") return "body";
    return char.ToLowerInvariant(name[0]) + name[1..];
}

// Necesario para los tests de integración con WebApplicationFactory.
public partial class Program;
