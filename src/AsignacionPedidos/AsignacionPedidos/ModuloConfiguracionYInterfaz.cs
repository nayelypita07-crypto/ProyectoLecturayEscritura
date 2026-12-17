namespace AsignacionPedidos;

public interface IRepositorioConfiguracion
{
    ConfiguracionHeuristica Obtener();
    void Guardar(ConfiguracionHeuristica configuracion);
}