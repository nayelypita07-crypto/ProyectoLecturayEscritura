using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages;

public class LoginModel : PageModel
{
    public const string RolSessionKey = "RolActivo";
    public const string UsuarioSessionKey = "UsuarioActivo";
    public const string RestauranteSessionKey = "RestauranteIdActivo";

    private record CuentaDemo(string Correo, string Clave, string Rol, int? RestauranteId, string NombreMostrado);

    private static readonly List<CuentaDemo> Cuentas = new()
    {
        new("cliente@demo.com", "Cliente123*", "Cliente", null, "Sofía (Cliente)"),
        new("parrilla@demo.com", "Cocina123*", "Restaurante", 1, "La Parrilla Express"),
        new("burger@demo.com", "Cocina123*", "Restaurante", 2, "Burger & Grill"),
        new("napolitana@demo.com", "Cocina123*", "Restaurante", 3, "Pizzería Napolitana"),
        new("admin@demo.com", "Admin123*", "Admin", null, "Administrador General")
    };

    [BindProperty]
    public string Correo { get; set; } = "";

    [BindProperty]
    public string Contrasena { get; set; } = "";

    public string? ErrorLogin { get; private set; }
    public string? RolActual { get; private set; }

    public void OnGet(string? logout = null)
    {
        if (!string.IsNullOrEmpty(logout))
        {
            HttpContext.Session.Remove(RolSessionKey);
            HttpContext.Session.Remove(UsuarioSessionKey);
            HttpContext.Session.Remove(RestauranteSessionKey);
        }

        RolActual = HttpContext.Session.GetString(RolSessionKey);
    }

    public IActionResult OnPost()
    {
        var correoLimpio = (Correo ?? "").Trim().ToLowerInvariant();
        var cuenta = Cuentas.FirstOrDefault(c =>
            c.Correo.Equals(correoLimpio, StringComparison.OrdinalIgnoreCase) &&
            c.Clave == Contrasena);

        if (cuenta == null)
        {
            ErrorLogin = "Correo o contraseña incorrectos. Revisa las credenciales o usa un acceso rápido de prueba.";
            return Page();
        }

        HttpContext.Session.SetString(RolSessionKey, cuenta.Rol);
        HttpContext.Session.SetString(UsuarioSessionKey, cuenta.NombreMostrado);

        if (cuenta.RestauranteId.HasValue)
            HttpContext.Session.SetInt32(RestauranteSessionKey, cuenta.RestauranteId.Value);
        else
            HttpContext.Session.Remove(RestauranteSessionKey);

        return cuenta.Rol switch
        {
            "Cliente" => RedirectToPage("/Cliente/Index"),
            "Restaurante" => RedirectToPage("/Restaurante/Index"),
            "Admin" => RedirectToPage("/Admin/Index"),
            _ => RedirectToPage("/Cliente/Index")
        };
    }
}