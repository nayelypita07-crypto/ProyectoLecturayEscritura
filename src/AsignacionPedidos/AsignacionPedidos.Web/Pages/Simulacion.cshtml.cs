using System.Text;
using AsignacionPedidos;
using AsignacionPedidos.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages;

public class SimulacionModel : PageModel
{
    public ModuloConfiguracion Config { get; }
    private readonly SimuladorExperimentos _simulador = new();

    public List<ResultadoComparacion> Comparaciones { get; private set; } = new();
    public ResultadoComparacion? DetalleSeleccionado { get; private set; }
    public List<ResultadoPerfilSensibilidad> SensibilidadHoraPico { get; private set; } = new();
    public string EscenarioActivo { get; private set; } = "E3";

    public SimulacionModel(ModuloConfiguracion config)
    {
        Config = config;
    }

    public void OnGet(string? escenario = null)
    {
        EscenarioActivo = string.IsNullOrWhiteSpace(escenario) ? "E3" : escenario.Trim().ToUpperInvariant();
        EjecutarSuite();
    }

    public IActionResult OnGetExportarCsv()
    {
        var escenarios = EscenariosSimulacion.ObtenerTodos();
        var comparaciones = _simulador.CompararTodos(escenarios, Config.ConfiguracionActual);
        string csv = SimuladorExperimentos.ExportarComparacionesCsv(comparaciones);
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();

        string nombreArchivo = $"resultados_sprint4_w1_{(Config.ConfiguracionActual.PesoTiempo * 100):F0}_w2_{(Config.ConfiguracionActual.PesoCarga * 100):F0}.csv";
        return File(bytes, "text/csv; charset=utf-8", nombreArchivo);
    }

    private void EjecutarSuite()
    {
        var escenarios = EscenariosSimulacion.ObtenerTodos();
        Comparaciones = _simulador.CompararTodos(escenarios, Config.ConfiguracionActual);
        DetalleSeleccionado = Comparaciones.FirstOrDefault(c =>
            string.Equals(c.CodigoEscenario, EscenarioActivo, StringComparison.OrdinalIgnoreCase))
            ?? Comparaciones.FirstOrDefault();

        var e2 = EscenariosSimulacion.CrearEscenario2HoraPico();
        SensibilidadHoraPico = _simulador.EjecutarAnalisisSensibilidad(
            e2, EscenariosSimulacion.PerfilesOperativosM5());
    }
}
