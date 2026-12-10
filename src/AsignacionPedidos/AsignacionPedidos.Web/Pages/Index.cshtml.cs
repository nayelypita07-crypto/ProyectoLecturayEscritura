using AsignacionPedidos;
using AsignacionPedidos.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages;

public class IndexModel : PageModel
{
    public ModuloInterfaz Interfaz { get; }

    [BindProperty]
    public string ProductoSeleccionado { get; set; } = "Hamburguesa";

    [BindProperty]
    public int? RestauranteElegidoId { get; set; }

    public List<EvaluacionClienteItem> EvaluacionCompleta { get; set; } = new();
    public Resultado? UltimoResultado { get; set; }

    public IndexModel(ModuloInterfaz interfaz)
    {
        Interfaz = interfaz;
    }

    public void OnGet()
    {
        EvaluacionCompleta = Interfaz.ObtenerVistaCompletaCliente(ProductoSeleccionado);
    }

    public IActionResult OnPostConsultar()
    {
        EvaluacionCompleta = Interfaz.ObtenerVistaCompletaCliente(ProductoSeleccionado);
        return Page();
    }

    public IActionResult OnPostConfirmar()
    {
        UltimoResultado = Interfaz.ConfirmarPedido(ProductoSeleccionado, RestauranteElegidoId);
        EvaluacionCompleta = Interfaz.ObtenerVistaCompletaCliente(ProductoSeleccionado);
        return Page();
    }
}