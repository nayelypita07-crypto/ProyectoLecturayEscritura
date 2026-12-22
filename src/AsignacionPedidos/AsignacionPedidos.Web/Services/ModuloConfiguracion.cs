using AsignacionPedidos;

namespace AsignacionPedidos.Web.Services;

// M5: Configuración dinámica de pesos conectada a MongoDB (REQ-06)
public class ModuloConfiguracion
{
    private readonly IRepositorioConfiguracion _repoMongo;
    public ConfiguracionHeuristica ConfiguracionActual { get; private set; }

    public ModuloConfiguracion(IRepositorioConfiguracion repoMongo)
    {
        _repoMongo = repoMongo;
        ConfiguracionActual = _repoMongo.Obtener();
    }

    public void ActualizarPesos(double pesoTiempo, double pesoCarga)
    {
        ConfiguracionActual.PesoTiempo = pesoTiempo;
        ConfiguracionActual.PesoCarga = pesoCarga;
        _repoMongo.Guardar(ConfiguracionActual);
    }

    public void ActualizarPesosPorcentaje(int porcentajeTiempo)
    {
        var clamped = Math.Clamp(porcentajeTiempo, 0, 100);
        double w1 = Math.Round(clamped / 100.0, 2);
        double w2 = Math.Round(1.0 - w1, 2);
        ActualizarPesos(w1, w2);
    }

    public int ObtenerPorcentajeTiempo() =>
        (int)Math.Round(ConfiguracionActual.PesoTiempo * 100.0);
}