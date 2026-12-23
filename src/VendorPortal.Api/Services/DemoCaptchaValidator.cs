namespace VendorPortal.Api.Services;

/// <summary>
/// Validación DEMO del captcha: acepta el código fijo "1234", el mismo
/// de la simulación del frontend, para poder probar el flujo completo
/// (incluido el 422) sin proveedor.
///
/// TODO antes de producción: reemplazar esta clase por la validación
/// server-side del proveedor captcha real (el captchaCode pasaría a ser
/// el token del proveedor) y agregar rate limiting al endpoint público.
/// El código no se guarda ni se devuelve en ninguna respuesta.
/// </summary>
public sealed class DemoCaptchaValidator
{
    private const string DemoCaptchaCode = "1234";

    public bool IsValid(string captchaCode) =>
        string.Equals(captchaCode.Trim(), DemoCaptchaCode, StringComparison.Ordinal);
}
