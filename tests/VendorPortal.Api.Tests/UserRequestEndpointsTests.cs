using System.Net;
using System.Net.Http.Json;
using VendorPortal.Api.Models;
using Xunit;

namespace VendorPortal.Api.Tests;

public sealed class UserRequestEndpointsTests
    : IClassFixture<AuthEndpointsTests.ApiFactory>
{
    private readonly HttpClient _client;

    public UserRequestEndpointsTests(AuthEndpointsTests.ApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    private static CreateUserRequestRequest ValidPayload(string email) => new(
        ContactName: "María Fernanda López",
        FullName: "Carlos Castillo León",
        CompanyName: "Transportes del Centro S.A. de C.V.",
        CompanyTaxId: "12.345.678/0001-90",
        Department: "Logística",
        Email: email,
        Telephone: "+5511987654321",
        PreferredLanguage: "es",
        // Máximo 40 caracteres: la pregunta anterior de ejemplo tenía 41.
        SecretQuestion: "¿Cuál fue tu primera mascota?",
        SecretAnswer: "respuesta-secreta-de-ejemplo",
        CaptchaCode: "1234");

    // TLD de 2 a 4 letras: ".example" ya no pasa el patrón de email.
    private static string UniqueEmail() =>
        $"solicitante-{Guid.NewGuid():N}@transportesdelcentro.com";

    [Fact]
    public async Task Create_ValidPayload_Returns201WithoutSecretOrCaptcha()
    {
        var email = UniqueEmail();
        var response = await _client.PostAsJsonAsync(
            "/api/user-requests", ValidPayload(email.ToUpperInvariant()));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var raw = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("secretAnswer", raw);
        Assert.DoesNotContain("respuesta-secreta-de-ejemplo", raw);
        Assert.DoesNotContain("captchaCode", raw);

        var body = System.Text.Json.JsonSerializer.Deserialize<UserRequestCreatedResponse>(
            raw, new System.Text.Json.JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true,
            });
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.Id);
        Assert.Matches(@"^UR-\d{4}-\d{6}$", body.RequestNumber);
        Assert.Equal("PENDING_APPROVAL", body.Status);
        Assert.Equal(email, body.Email); // normalizado a minúsculas
        Assert.Equal("+5511987654321", body.Telephone); // '+' inicial válido
        Assert.Equal("es", body.PreferredLanguage);
    }

    [Fact]
    public async Task Create_EmptyOptionalFields_ReturnsNull()
    {
        var payload = ValidPayload(UniqueEmail()) with
        {
            ContactName = "  ",
            Department = null,
        };
        var response = await _client.PostAsJsonAsync("/api/user-requests", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<UserRequestCreatedResponse>();
        Assert.NotNull(body);
        Assert.Null(body.ContactName);
        Assert.Null(body.Department);
    }

    [Fact]
    public async Task Create_SeededDemoEmail_Returns409()
    {
        // Mayúsculas: se normaliza a minúsculas antes de comparar con
        // el email sembrado demo@schaeffler.com.
        var response = await _client.PostAsJsonAsync(
            "/api/user-requests", ValidPayload("DEMO@schaeffler.com"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<FieldErrorApiErrorResponse>();
        Assert.NotNull(body);
        Assert.Equal("EMAIL_ALREADY_REGISTERED", body.Error.Code);
        Assert.Contains(body.Error.Fields, f => f.Field == "email");
    }

    [Fact]
    public async Task Create_DuplicateInsertedEmail_Returns409()
    {
        var email = UniqueEmail();
        var first = await _client.PostAsJsonAsync("/api/user-requests", ValidPayload(email));
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await _client.PostAsJsonAsync(
            "/api/user-requests", ValidPayload(email.ToUpperInvariant()));
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        var body = await second.Content.ReadFromJsonAsync<FieldErrorApiErrorResponse>();
        Assert.Equal("EMAIL_ALREADY_REGISTERED", body!.Error.Code);
    }

    [Fact]
    public async Task Create_InvalidCaptcha_Returns422()
    {
        var payload = ValidPayload(UniqueEmail()) with { CaptchaCode = "9999" };
        var response = await _client.PostAsJsonAsync("/api/user-requests", payload);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<FieldErrorApiErrorResponse>();
        Assert.NotNull(body);
        Assert.Equal("CAPTCHA_INVALID", body.Error.Code);
        Assert.Contains(body.Error.Fields, f => f.Field == "captchaCode");
    }

    [Fact]
    public async Task Create_InvalidPayload_Returns400WithFields()
    {
        var payload = ValidPayload("no-es-un-email") with
        {
            FullName = "  ",
            PreferredLanguage = "fr",
        };
        var response = await _client.PostAsJsonAsync("/api/user-requests", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<FieldErrorApiErrorResponse>();
        Assert.NotNull(body);
        Assert.Equal("VALIDATION_ERROR", body.Error.Code);
        Assert.Contains(body.Error.Fields,
            f => f.Field == "fullName" && f.Code == "REQUIRED");
        Assert.Contains(body.Error.Fields,
            f => f.Field == "email" && f.Code == "INVALID_EMAIL");
        Assert.Contains(body.Error.Fields,
            f => f.Field == "preferredLanguage" && f.Code == "INVALID_LANGUAGE");
    }

    // Máximo 40 caracteres en todas las propiedades capturables que no
    // son email/telephone (esos tienen su propio formato): con 41 debe
    // responder 400 VALIDATION_ERROR y el field correspondiente.
    [Theory]
    [InlineData("contactName")]
    [InlineData("fullName")]
    [InlineData("companyName")]
    [InlineData("companyTaxId")]
    [InlineData("department")]
    [InlineData("secretQuestion")]
    [InlineData("secretAnswer")]
    [InlineData("captchaCode")]
    public async Task Create_FieldWith41Characters_Returns400WithField(string field)
    {
        var tooLong = new string('a', 41);
        var payload = ValidPayload(UniqueEmail());
        payload = field switch
        {
            "contactName" => payload with { ContactName = tooLong },
            "fullName" => payload with { FullName = tooLong },
            "companyName" => payload with { CompanyName = tooLong },
            "companyTaxId" => payload with { CompanyTaxId = tooLong },
            "department" => payload with { Department = tooLong },
            "secretQuestion" => payload with { SecretQuestion = tooLong },
            "secretAnswer" => payload with { SecretAnswer = tooLong },
            "captchaCode" => payload with { CaptchaCode = tooLong },
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, null),
        };
        var response = await _client.PostAsJsonAsync("/api/user-requests", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<FieldErrorApiErrorResponse>();
        Assert.NotNull(body);
        Assert.Equal("VALIDATION_ERROR", body.Error.Code);
        Assert.Contains(body.Error.Fields,
            f => f.Field == field && f.Code == "TOO_LONG");
    }

    [Fact]
    public async Task Create_FieldWith40Characters_Returns201()
    {
        var payload = ValidPayload(UniqueEmail()) with
        {
            FullName = new string('a', 40),
        };
        var response = await _client.PostAsJsonAsync("/api/user-requests", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    // Patrón ^[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,4}$ sobre el email
    // normalizado a minúsculas.
    [Theory]
    [InlineData("no-es-un-email")]
    [InlineData("carlos@transportesdelcentro.example")] // TLD de más de 4
    [InlineData("carlos@transportesdelcentro.c")] // TLD de 1
    [InlineData("carlos@transportesdelcentro")] // sin TLD
    [InlineData("carlos castillo@transportesdelcentro.com")] // espacio
    [InlineData("carlos@@transportesdelcentro.com")]
    public async Task Create_InvalidEmail_Returns400WithEmailField(string email)
    {
        var response = await _client.PostAsJsonAsync(
            "/api/user-requests", ValidPayload(email));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<FieldErrorApiErrorResponse>();
        Assert.NotNull(body);
        Assert.Equal("VALIDATION_ERROR", body.Error.Code);
        Assert.Contains(body.Error.Fields,
            f => f.Field == "email" && f.Code == "INVALID_EMAIL");
    }

    // Patrón ^\+?\d{1,15}$: '+' único y solo al inicio, 1 a 15 dígitos.
    [Theory]
    [InlineData("55+11987654321")] // '+' en medio
    [InlineData("++5511987654321")] // doble '+'
    [InlineData("+1234567890123456")] // 16 dígitos
    [InlineData("1234567890123456")] // 16 dígitos sin '+'
    [InlineData("+55 11 98765-4321")] // espacios y guión (formato anterior)
    [InlineData("(55)11987654321")] // paréntesis
    [InlineData("5511abc54321")] // letras
    [InlineData("+")] // sin dígitos
    public async Task Create_InvalidTelephone_Returns400WithTelephoneField(
        string telephone)
    {
        var payload = ValidPayload(UniqueEmail()) with { Telephone = telephone };
        var response = await _client.PostAsJsonAsync("/api/user-requests", payload);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<FieldErrorApiErrorResponse>();
        Assert.NotNull(body);
        Assert.Equal("VALIDATION_ERROR", body.Error.Code);
        Assert.Contains(body.Error.Fields,
            f => f.Field == "telephone" && f.Code == "INVALID_TELEPHONE");
    }

    [Theory]
    [InlineData("5511987654321")] // sin '+'
    [InlineData("+123456789012345")] // 15 dígitos con '+', el máximo
    [InlineData("1")] // 1 dígito, el mínimo
    public async Task Create_ValidTelephone_Returns201(string telephone)
    {
        var payload = ValidPayload(UniqueEmail()) with { Telephone = telephone };
        var response = await _client.PostAsJsonAsync("/api/user-requests", payload);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<UserRequestCreatedResponse>();
        Assert.NotNull(body);
        Assert.Equal(telephone, body.Telephone);
    }
}
