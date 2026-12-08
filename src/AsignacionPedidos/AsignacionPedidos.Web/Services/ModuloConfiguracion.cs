using AsignacionPedidos;

namespace AsignacionPedidos.Web.Services;

// M5: Configuración dinámica de pesos sin tocar el código (REQ-06)
public class ModuloConfiguracion
{
    public ConfiguracionHeuristica ConfiguracionActual { get; private set; }

    public ModuloConfiguracion(IConfiguration configuration)
    {
        ConfiguracionActual = new ConfiguracionHeuristica
        {
            PesoTiempo = configuration.GetValue<double?>("Heuristica:PesoTiempo") ?? 0.6,
            PesoCarga = configuration.GetValue<double?>("Heuristica:PesoCarga") ?? 0.4
        };
    }

    public void ActualizarPesos(double pesoTiempo, double pesoCarga)
    {
        ConfiguracionActual.PesoTiempo = pesoTiempo;
        ConfiguracionActual.PesoCarga = pesoCarga;
    }
}