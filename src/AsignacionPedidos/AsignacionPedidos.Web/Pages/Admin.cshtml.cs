using AsignacionPedidos.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages;

public class AdminModel : PageModel
{
    private readonly ModuloConfiguracion _configService;

    public ModuloInterfaz Interfaz { get; }
    public int PorcentajeTiempo { get; private set; }
    public string? MensajePolitica { get; set; }

    public AdminModel(ModuloConfiguracion configService, ModuloInterfaz interfaz)
    {
        _configService = configService;
        Interfaz = interfaz;
    }

    private IActionResult? ValidarRolAdmin()
    {
        var rol = HttpContext.Session.GetString(LoginModel.RolSessionKey);
        if (string.IsNullOrEmpty(rol) || rol != "Admin")
            return RedirectToPage("/Login");

        return null;
    }

    public IActionResult OnGet()
    {
        var denegado = ValidarRolAdmin();
        if (denegado != null) return denegado;

        CargarEstado();
        return Page();
    }

    public IActionResult OnPostAplicarPolitica(int porcentajeTiempo)
    {
        var denegado = ValidarRolAdmin();
        if (denegado != null) return denegado;

        var clamped = Math.Clamp(porcentajeTiempo, 0, 100);
        _configService.ActualizarPesosPorcentaje(clamped);
        MensajePolitica = $"Política actualizada: {clamped}% rapidez de entrega y {100 - clamped}% cuidado de cocina.";
        CargarEstado();
        return Page();
    }

    private void CargarEstado()
    {
        Interfaz.RefrescarDesdeBases();
        PorcentajeTiempo = _configService.ObtenerPorcentajeTiempo();
    }
}