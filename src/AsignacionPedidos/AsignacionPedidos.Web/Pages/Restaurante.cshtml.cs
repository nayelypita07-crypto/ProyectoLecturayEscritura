using AsignacionPedidos.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages;

public class RestauranteModel : PageModel
{
    public ModuloInterfaz Interfaz { get; }
    public string? MensajeOperativo { get; set; }
    public string? MensajeError { get; set; }

    public RestauranteModel(ModuloInterfaz interfaz)
    {
        Interfaz = interfaz;
    }

    public IActionResult OnGet()
    {
        var rol = HttpContext.Session.GetString(LoginModel.RolSessionKey);
        if (string.IsNullOrEmpty(rol) || (rol != "Restaurante" && rol != "Admin"))
            return RedirectToPage("/Login");

        return Page();
    }

    private bool TieneAccesoARestaurante(int restauranteId)
    {
        var rol = HttpContext.Session.GetString(LoginModel.RolSessionKey);
        if (string.IsNullOrEmpty(rol))
            return false;

        if (rol == "Admin")
            return true;

        if (rol == "Restaurante")
        {
            var restauranteSesionId = HttpContext.Session.GetInt32(LoginModel.RestauranteSessionKey);
            return restauranteSesionId.HasValue && restauranteSesionId.Value == restauranteId;
        }

        return false;
    }

    public IActionResult OnPostDespachar(int restauranteId, int pedidoId)
    {
        if (!TieneAccesoARestaurante(restauranteId))
        {
            MensajeError = "Acceso denegado: no puedes despachar comandas de otro local.";
            return Page();
        }

        var rest = Interfaz.Restaurantes.FirstOrDefault(r => r.Id == restauranteId);
        var ok = Interfaz.DespacharComanda(restauranteId, pedidoId);

        MensajeOperativo = ok
            ? $"Comanda #{pedidoId} despachada en {rest?.Nombre}. Cupo de cocina liberado."
            : $"No se pudo despachar la comanda #{pedidoId} (puede que ya haya sido despachada).";

        return Page();
    }

    public IActionResult OnPostLiberar(int restauranteId)
    {
        if (!TieneAccesoARestaurante(restauranteId))
        {
            MensajeError = "Acceso denegado: no puedes modificar otro local.";
            return Page();
        }

        var rest = Interfaz.Restaurantes.FirstOrDefault(r => r.Id == restauranteId);
        Interfaz.LiberarPedido(restauranteId);
        MensajeOperativo = $"Cupo liberado en {rest?.Nombre}.";
        return Page();
    }

    public IActionResult OnPostActualizarLocal(int restauranteId, int capacidadMaxima, bool disponible, Dictionary<string, int> tiempos)
    {
        if (!TieneAccesoARestaurante(restauranteId))
        {
            MensajeError = "Acceso denegado: no puedes editar otro local.";
            return Page();
        }

        var rest = Interfaz.Restaurantes.FirstOrDefault(r => r.Id == restauranteId);
        Interfaz.ActualizarConfiguracionRestaurante(restauranteId, capacidadMaxima, disponible, tiempos);
        MensajeOperativo = $"Parámetros operativos actualizados para {rest?.Nombre}.";
        return Page();
    }
}