using AsignacionPedidos;
using AsignacionPedidos.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages;

public class IndexModel : PageModel
{
    public ModuloInterfaz Interfaz { get; }
    public ModuloConfiguracion Config { get; }

    [BindProperty]
    public string ProductoSeleccionado { get; set; } = "Hamburguesa";

    [BindProperty]
    public int? RestauranteElegidoId { get; set; }

    [BindProperty]
    public double PesoTiempo { get; set; }

    [BindProperty]
    public double PesoCarga { get; set; }

    public List<Opcion> OpcionesCalculadas { get; set; } = new();
    public Resultado? UltimoResultado { get; set; }

    public IndexModel(ModuloInterfaz interfaz, ModuloConfiguracion config)
    {
        Interfaz = interfaz;
        Config = config;
    }

    public void OnGet()
    {
        PesoTiempo = Config.ConfiguracionActual.PesoTiempo;
        PesoCarga = Config.ConfiguracionActual.PesoCarga;
        OpcionesCalculadas = Interfaz.ConsultarOpciones(ProductoSeleccionado);
    }

    public IActionResult OnPostConsultar()
    {
        PesoTiempo = Config.ConfiguracionActual.PesoTiempo;
        PesoCarga = Config.ConfiguracionActual.PesoCarga;
        OpcionesCalculadas = Interfaz.ConsultarOpciones(ProductoSeleccionado);
        return Page();
    }

    public IActionResult OnPostConfirmar()
    {
        UltimoResultado = Interfaz.ConfirmarPedido(ProductoSeleccionado, RestauranteElegidoId);
        PesoTiempo = Config.ConfiguracionActual.PesoTiempo;
        PesoCarga = Config.ConfiguracionActual.PesoCarga;
        OpcionesCalculadas = Interfaz.ConsultarOpciones(ProductoSeleccionado);
        return Page();
    }

    public IActionResult OnPostActualizarPesos()
    {
        Config.ActualizarPesos(PesoTiempo, PesoCarga);
        OpcionesCalculadas = Interfaz.ConsultarOpciones(ProductoSeleccionado);
        return Page();
    }

    public IActionResult OnPostLiberar(int restauranteId)
    {
        Interfaz.LiberarPedido(restauranteId);
        return RedirectToPage();
    }
}