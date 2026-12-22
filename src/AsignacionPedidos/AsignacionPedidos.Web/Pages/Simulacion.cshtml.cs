using System.Text;
using AsignacionPedidos;
using AsignacionPedidos.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages;

public class SimulacionModel : PageModel
{
    public const int CantidadSemillasPorDefecto = 30;
    public const double VariacionTiempoRealPorDefecto = 0.20;

    public ModuloConfiguracion Config { get; }
    private readonly SimuladorExperimentos _simulador = new();

    public List<ResultadoMultiSemilla> ResultadosMultiSemilla { get; private set; } = new();
    public ResultadoComparacion? DetalleSeleccionado { get; private set; }
    public List<ResultadoSensibilidadMultiSemilla> SensibilidadHoraPico { get; private set; } = new();
    public List<ResultadoSensibilidadMultiSemilla> SensibilidadSaturacion { get; private set; } = new();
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
        var resultados = _simulador.CompararTodosMultiSemilla(
            EscenariosSimulacion.ObtenerFabricasEscenarios(),
            CantidadSemillasPorDefecto,
            Config.ConfiguracionActual,
            VariacionTiempoRealPorDefecto);

        string csv = SimuladorExperimentos.ExportarMultiSemillaCsv(resultados);
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();

        string nombreArchivo = $"resultados_sprint4_30semillas_w1_{(Config.ConfiguracionActual.PesoTiempo * 100):F0}_w2_{(Config.ConfiguracionActual.PesoCarga * 100):F0}.csv";
        return File(bytes, "text/csv; charset=utf-8", nombreArchivo);
    }

    private void EjecutarSuite()
    {
        ResultadosMultiSemilla = _simulador.CompararTodosMultiSemilla(
            EscenariosSimulacion.ObtenerFabricasEscenarios(),
            CantidadSemillasPorDefecto,
            Config.ConfiguracionActual,
            VariacionTiempoRealPorDefecto);

        var seleccionado = ResultadosMultiSemilla.FirstOrDefault(r =>
            string.Equals(r.CodigoEscenario, EscenarioActivo, StringComparison.OrdinalIgnoreCase))
            ?? ResultadosMultiSemilla.FirstOrDefault();

        DetalleSeleccionado = seleccionado?.Corridas.FirstOrDefault();

        SensibilidadHoraPico = _simulador.EjecutarSensibilidadMultiSemilla(
            EscenariosSimulacion.CrearEscenario2HoraPico,
            EscenariosSimulacion.PerfilesOperativosM5(),
            CantidadSemillasPorDefecto,
            VariacionTiempoRealPorDefecto,
            semillaBase: 202);

        SensibilidadSaturacion = _simulador.EjecutarSensibilidadMultiSemilla(
            EscenariosSimulacion.CrearEscenario6Saturacion1000,
            EscenariosSimulacion.PerfilesOperativosM5(),
            CantidadSemillasPorDefecto,
            VariacionTiempoRealPorDefecto,
            semillaBase: 606);
    }
}
