# Vendor Portal — Backend (.NET 10)

API del Schaeffler Vendors Portal Brasil en ASP.NET Core (.NET 10, C#).
Esta primera entrega implementa el **login con JWT**: el frontend envía
usuario y contraseña, recibe un token y lo manda en cada petición como
`Authorization: Bearer <token>`.

## Estructura

```text
src/VendorPortal.Api/
  Program.cs                  JWT Bearer, CORS, OpenAPI, DI
  Controllers/AuthController.cs
  Models/AuthDtos.cs          LoginRequest, LoginResponse, AuthenticatedUser, errores
  Services/AuthService.cs     validación contra el usuario demo de configuración
  Services/JwtTokenService.cs emisión del token
  Services/PasswordHasher.cs  PBKDF2-SHA256
  Configuration/AuthOptions.cs
tests/VendorPortal.Api.Tests/ tests de integración de login y /me
```

## Cómo correr

Requiere el SDK de .NET 10. La clave de firma JWT no va en el repo:
antes del primer arranque configúrala en user-secrets con una clave
larga y aleatoria de al menos 32 caracteres.

```bash
dotnet user-secrets set "Jwt:SigningKey" "<clave-larga-y-aleatoria>" --project src/VendorPortal.Api
dotnet run --project src/VendorPortal.Api
```

Queda en `http://localhost:5080` (perfil `http` de `launchSettings.json`,
entorno Development). El documento OpenAPI se sirve en
`http://localhost:5080/openapi/v1.json` solo en desarrollo.

## Probar el login

Usuario demo (temporal, en configuración): `demo@schaeffler.example` con la
misma contraseña de la demo del frontend. La contraseña **no** está en texto
plano en el repo: en `appsettings.json` solo va su hash PBKDF2 con salt.

```bash
# Login -> devuelve token, expiración y usuario
curl -s -X POST http://localhost:5080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"username":"demo@schaeffler.example","password":"<contraseña-demo>"}'

# Endpoint protegido con el token recibido
curl -s http://localhost:5080/api/auth/me \
  -H "Authorization: Bearer <token>"
```

### Contrato

`POST /api/auth/login` con `{ "username": "...", "password": "..." }`:

- `200` → `{ token, tokenType: "Bearer", expiresAt, user: { id, username, displayName, email, roles } }`
- `400` si faltan usuario o contraseña → `{ status, error: { code: "VALIDATION_ERROR", message } }`
- `401` si las credenciales no coinciden → código `INVALID_CREDENTIALS`,
  sin revelar si falló el usuario o la contraseña.

`GET /api/auth/me` con el header Bearer devuelve el usuario del token;
sin token o con token inválido/expirado responde `401` código `UNAUTHORIZED`
con la misma forma de error.

## Configuración

| Sección | Qué controla |
|---|---|
| `Jwt` | `Issuer`, `Audience`, `SigningKey`, `ExpirationHours` (8 por defecto) |
| `DemoUser` | usuario demo temporal y su hash PBKDF2 |
| `Cors` | orígenes permitidos: frontend local y demo en Vercel |

La clave de firma **nunca va en el repo**, tampoco en
`appsettings.Development.json`. En desarrollo va en user-secrets y en
producción debe venir de la variable de entorno
`Jwt__SigningKey` (mínimo 32 caracteres) o de un secreto, y hay que
**cambiar el usuario demo** antes de exponer la API: el siguiente paso es
mover los usuarios a base de datos con contraseñas hasheadas y retirar la
sección `DemoUser`.

Ejemplo con user-secrets en desarrollo:

```bash
dotnet user-secrets set "Jwt:SigningKey" "<clave-larga-y-aleatoria>" --project src/VendorPortal.Api
```

## Tests

```bash
dotnet test
```

Cubren login correcto, contraseña incorrecta (401), falta de contraseña
(400) y `/api/auth/me` sin token (401) y con token (200).

## Siguiente paso

Base de datos de usuarios y los endpoints ya contratados en el frontend
(`POST /api/user-requests`, `GET /api/branches`, `GET /api/payment-extracts`),
protegidos con el mismo JWT.
