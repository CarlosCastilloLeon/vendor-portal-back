# Vendor Portal — Backend (.NET 10)

API del Schaeffler Vendors Portal Brasil en ASP.NET Core (.NET 10, C#).
Implementa el **login con JWT**, la **API de Payment Extract** y la
**solicitud pública de nuevo usuario** (`POST /api/user-requests`): el
frontend envía usuario y contraseña, recibe un token y lo manda en cada
petición protegida como `Authorization: Bearer <token>`.

## Estructura

```text
src/VendorPortal.Api/
  Program.cs                  JWT Bearer, CORS, OpenAPI, DI
  Controllers/AuthController.cs
  Controllers/PaymentExtractController.cs  GET /api/branches y /api/payment-extracts
  Controllers/UserRequestsController.cs    POST /api/user-requests (público)
  Models/AuthDtos.cs          LoginRequest, LoginResponse, AuthenticatedUser, errores
  Models/PaymentExtractDtos.cs
  Models/UserRequestDtos.cs   payload, respuesta 201 y errores por campo
  Repositories/               IPaymentExtractRepository / IUserRequestRepository + memoria
  Services/PaymentExtractService.cs  filtros, orden y paginación
  Services/UserRequestService.cs     validación, captcha y alta de la solicitud
  Services/DemoCaptchaValidator.cs   captcha demo 1234 (reemplazar en producción)
  Services/AuthService.cs     validación contra el usuario demo de configuración
  Services/JwtTokenService.cs emisión del token
  Services/PasswordHasher.cs  PBKDF2-SHA256
  Configuration/AuthOptions.cs
tests/VendorPortal.Api.Tests/ tests de integración de login, /me, Payment Extract y user-requests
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
(400), `/api/auth/me` sin token (401) y con token (200), y Payment Extract:
branches y búsqueda sin token (401), filtros por filial/status/fechas,
orden por valor con paginación y parámetros inválidos (400), y user-requests:
alta válida (201, sin secretAnswer ni captchaCode), opcionales vacíos como
`null`, email sembrado e insertado duplicados (409), captcha inválido (422),
payload inválido (400 con `fields[]`), el máximo de 40 caracteres
(41 → 400 con su `field`, 40 → 201) y los formatos de email/telephone
(válidos e inválidos, ver abajo).

## Payment Extract

Ambos endpoints exigen el JWT (`Authorization: Bearer <token>`); sin token
responden `401 UNAUTHORIZED`. Los datos son semilla en memoria equivalentes
a los del mock del frontend (6 filiales, 13 registros), detrás de
`IPaymentExtractRepository` para cambiarlos por base de datos después.

`GET /api/branches` devuelve el catálogo del dropdown:
`[{ code, name, city, state }]`. La opción "Todas" de la interfaz equivale
a no enviar `branch` en la búsqueda.

`GET /api/payment-extracts` con los filtros y ordenamientos de la interfaz:

| Parámetro | Descripción |
|---|---|
| `branch` | Código de filial; ausente = todas |
| `reference` | Búsqueda parcial, sin mayúsculas ni acentos |
| `status` | Repetible: `Pending` \| `Cleared` \| `Paid` \| `Error`; ausente = todos |
| `dateField` | `payment` (defecto) \| `due` \| `issue`: fecha a la que aplican `from`/`to` |
| `from` / `to` | Rango inclusivo `yyyy-MM-dd`; `from` debe ser ≤ `to` |
| `page` / `size` | Página base 0 (defecto 0) y tamaño 1–100 (defecto 5) |
| `sort` | `campo,dirección`: `branch`\|`reference`\|`payment`\|`value`\|`status`, `asc`\|`desc` (defecto `payment,desc`; `amount` se acepta como alias de `value`) |

Respuesta `200`: página `{ content, totalElements, totalPages, page, size }`
con registros `{ branch, reference, issue, posted, due, payment, value,
type, text, status }` (fechas `dd/MM/yy` y valor con formato, igual que la
simulación del frontend). Parámetros inválidos responden `400` con
`{ status, error: { code: "VALIDATION_ERROR", message, fields: [...] } }`.

```bash
curl -s "http://localhost:5080/api/payment-extracts?branch=28644&status=Pending&status=Cleared&dateField=payment&from=2026-07-01&to=2026-07-31&page=0&size=5&sort=payment,desc" \
  -H "Authorization: Bearer <token>"
```

## User Requests (New User)

`POST /api/user-requests` es **público, sin JWT** (es el alta de quien
todavía no tiene cuenta). Contrato completo en el frontend:
`docs/api/user-requests-api.md` y `docs/api/user-request-create.example.json`.

- Payload: `contactName` y `department` opcionales (vacío → `null` en la
  respuesta); `fullName`, `companyName`, `companyTaxId`, `email`,
  `telephone`, `preferredLanguage` (`pt`|`es`|`en`), `secretQuestion`,
  `secretAnswer` y `captchaCode` requeridos.
- Longitud máxima **40 caracteres** en `contactName`, `fullName`,
  `companyName`, `companyTaxId`, `department`, `secretQuestion`,
  `secretAnswer` y `captchaCode`, conservando los mínimos de cada campo
  (`fullName` 3, `companyName` 2, `companyTaxId` 1, `secretQuestion` 5,
  `secretAnswer` 2, `captchaCode` 1; los opcionales sin mínimo). Con 41 o
  más → `400 VALIDATION_ERROR` con el `field` correspondiente
  (`TOO_LONG`). Ojo con `captchaCode`: hoy el demo es `1234`, pero al
  pasar al proveedor captcha real habrá que revisar este límite, porque
  su token podría exceder los 40 caracteres.
- Formato de contacto (validación estándar, la misma del frontend):
  - `email`: se normaliza a minúsculas antes de validar, guardar y
    comparar duplicados, y debe cumplir
    `^[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,4}$`. Ojo: el TLD queda en
    2 a 4 letras, así que un dominio `.example` ya no pasa. Inválido →
    `400 VALIDATION_ERROR` con field `email` (`INVALID_EMAIL`).
  - `telephone`: debe cumplir `^\+?\d{1,15}$`, es decir solo dígitos
    (1 a 15) con un único `+` opcional al inicio; sin espacios,
    guiones, paréntesis ni letras (el formato `+55 11 98765-4321` ya
    no pasa: va `+5511987654321`). Inválido → `400 VALIDATION_ERROR`
    con field `telephone` (`INVALID_TELEPHONE`).
- `201` → `{ id (UUID), requestNumber (folio UR-AAAA-NNNNNN secuencial),
  status: "PENDING_APPROVAL", createdAt (ISO 8601 UTC), ...datos }`, sin
  `secretAnswer` ni `captchaCode`.
- `400 VALIDATION_ERROR`, `422 CAPTCHA_INVALID` y
  `409 EMAIL_ALREADY_REGISTERED`, con la forma común
  `{ status, error: { code, message, fields: [{ field, code, message }] } }`.
  Ojo: en este contrato `fields` son objetos; en Payment Extract son
  `string[]`.
- `secretAnswer` se guarda solo como hash PBKDF2-SHA256 con salt (nunca en
  texto plano ni en respuestas). El captcha es **demo**: código fijo `1234`
  validado en servidor (`DemoCaptchaValidator`), igual que la simulación
  del frontend. Antes de producción hay que reemplazarlo por el proveedor
  captcha real y agregar rate limiting al endpoint público.
- Las solicitudes viven en memoria detrás de `IUserRequestRepository`
  (se pierden al reiniciar), con el email `demo@schaeffler.com`
  sembrado como ya registrado para probar el 409 (con `.com` porque
  `.example` ya no pasa el patrón de email; el usuario demo de login
  sigue siendo `demo@schaeffler.example`). El duplicado y el folio
  se asignan de forma atómica (thread-safe).

```bash
curl -s -X POST http://localhost:5080/api/user-requests \
  -H "Content-Type: application/json" \
  -d '{"contactName":"María Fernanda López","fullName":"Carlos Castillo León","companyName":"Transportes del Centro S.A. de C.V.","companyTaxId":"12.345.678/0001-90","department":"Logística","email":"carlos.castillo@transportesdelcentro.com","telephone":"+5511987654321","preferredLanguage":"es","secretQuestion":"¿Cuál fue tu primera mascota?","secretAnswer":"respuesta-secreta-de-ejemplo","captchaCode":"1234"}'
```

## Siguiente paso

Base de datos (usuarios, pagos y solicitudes reales, con índice único en
email), proveedor captcha real con rate limiting en el endpoint público y
flujo de aprobación de solicitudes (`APPROVED` / `REJECTED` + correo de
activación).
