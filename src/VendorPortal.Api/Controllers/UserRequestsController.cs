using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VendorPortal.Api.Models;
using VendorPortal.Api.Services;

namespace VendorPortal.Api.Controllers;

/// <summary>
/// Solicitud pública de nuevo usuario (New User). Sin JWT: es el alta
/// de quien todavía no tiene cuenta. Contrato:
/// docs/api/user-requests-api.md del frontend.
/// </summary>
[ApiController]
public sealed class UserRequestsController(UserRequestService service) : ControllerBase
{
    /// <summary>
    /// Crea la solicitud en estado PENDING_APPROVAL y devuelve 201 con
    /// id UUID, folio UR-AAAA-NNNNNN y createdAt. Errores con la forma
    /// común: 400 VALIDATION_ERROR, 422 CAPTCHA_INVALID y
    /// 409 EMAIL_ALREADY_REGISTERED, siempre con fields[].
    /// </summary>
    [HttpPost("api/user-requests")]
    [AllowAnonymous]
    [ProducesResponseType<UserRequestCreatedResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<FieldErrorApiErrorResponse>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<FieldErrorApiErrorResponse>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<FieldErrorApiErrorResponse>(StatusCodes.Status422UnprocessableEntity)]
    public IActionResult Create([FromBody] CreateUserRequestRequest? request)
    {
        var result = service.Create(request);
        if (result.IsSuccess)
        {
            return StatusCode(StatusCodes.Status201Created, result.Created);
        }

        return StatusCode(
            result.ErrorStatus,
            new FieldErrorApiErrorResponse(
                result.ErrorStatus,
                new FieldErrorApiErrorDetail(
                    result.ErrorCode!,
                    result.ErrorMessage!,
                    result.ErrorFields ?? [])));
    }
}
