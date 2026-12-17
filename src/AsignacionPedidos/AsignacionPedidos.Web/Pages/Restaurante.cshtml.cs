using AsignacionPedidos.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages;

public class RestauranteModel : PageModel
{
    public ModuloInterfaz Interfaz { get; }
    public string? MensajeOperativo { get; set; }

    public RestauranteModel(ModuloInterfaz interfaz)
    {
        Interfaz = interfaz;
    }

    public void OnGet() { }

    public IActionResult OnPostDespachar(int restauranteId, int pedidoId)
    {
        var rest = Interfaz.Restaurantes.FirstOrDefault(r => r.Id == restauranteId);
        var ok = Interfaz.DespacharComanda(restauranteId, pedidoId);

        MensajeOperativo = ok
            ? $"Comanda #{pedidoId} despachada en {rest?.Nombre}. Cupo de cocina liberado."
            : $"No se pudo despachar la comanda #{pedidoId} (puede que ya haya sido despachada).";

        return Page();
    }

    public IActionResult OnPostLiberar(int restauranteId)
    {
        var rest = Interfaz.Restaurantes.FirstOrDefault(r => r.Id == restauranteId);
        Interfaz.LiberarPedido(restauranteId);
        MensajeOperativo = $"Cupo liberado en {rest?.Nombre}.";
        return Page();
    }

    public IActionResult OnPostActualizarLocal(int restauranteId, int capacidadMaxima, bool disponible, Dictionary<string, int> tiempos)
    {
        var rest = Interfaz.Restaurantes.FirstOrDefault(r => r.Id == restauranteId);
        Interfaz.ActualizarConfiguracionRestaurante(restauranteId, capacidadMaxima, disponible, tiempos);
        MensajeOperativo = $"Parámetros operativos actualizados para {rest?.Nombre}.";
        return Page();
    }
}