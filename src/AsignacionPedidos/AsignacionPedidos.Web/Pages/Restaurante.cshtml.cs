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

    public IActionResult OnPostLiberar(int restauranteId)
    {
        var rest = Interfaz.Restaurantes.FirstOrDefault(r => r.Id == restauranteId);
        Interfaz.LiberarPedido(restauranteId);
        MensajeOperativo = $"Pedido despachado en {rest?.Nombre}. Se liberó 1 cupo en cocina.";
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