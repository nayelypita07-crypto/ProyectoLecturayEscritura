using AsignacionPedidos.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages;

public class AdminModel : PageModel
{
    public ModuloConfiguracion Config { get; }
    public ModuloInterfaz Interfaz { get; }

    public int PorcentajeTiempo { get; set; }
    public string? MensajePolitica { get; set; }

    public AdminModel(ModuloConfiguracion config, ModuloInterfaz interfaz)
    {
        Config = config;
        Interfaz = interfaz;
    }

    public void OnGet()
    {
        PorcentajeTiempo = (int)Math.Round(Config.ConfiguracionActual.PesoTiempo * 100);
    }

    public IActionResult OnPostAplicarPolitica(int porcentajeTiempo)
    {
        porcentajeTiempo = Math.Clamp(porcentajeTiempo, 0, 100);
        double w1 = Math.Round(porcentajeTiempo / 100.0, 2);
        double w2 = Math.Round(1.0 - w1, 2);

        Config.ActualizarPesos(w1, w2);
        PorcentajeTiempo = porcentajeTiempo;
        MensajePolitica = $"Política global aplicada: {porcentajeTiempo}% Prioridad Tiempo (w1 = {w1:F2}) y {100 - porcentajeTiempo}% Prioridad Carga (w2 = {w2:F2}).";
        return Page();
    }
}