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
}