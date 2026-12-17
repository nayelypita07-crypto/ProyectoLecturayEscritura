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

    public IActionResult OnGet()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString(LoginModel.RolSessionKey)))
            return RedirectToPage("/Login");

        EvaluacionCompleta = Interfaz.ObtenerVistaCompletaCliente(ProductoSeleccionado);
        return Page();
    }

    public IActionResult OnPostConsultar()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString(LoginModel.RolSessionKey)))
            return RedirectToPage("/Login");

        EvaluacionCompleta = Interfaz.ObtenerVistaCompletaCliente(ProductoSeleccionado);
        return Page();
    }

    public IActionResult OnPostConfirmar()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString(LoginModel.RolSessionKey)))
            return RedirectToPage("/Login");

        UltimoResultado = Interfaz.ConfirmarPedido(ProductoSeleccionado, RestauranteElegidoId);
        EvaluacionCompleta = Interfaz.ObtenerVistaCompletaCliente(ProductoSeleccionado);
        return Page();
    }
}