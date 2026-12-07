using System.Collections.Generic;
using System.Linq;

namespace AsignacionPedidos;

// Heurística multiobjetivo: M1 -> M3 (usa M2) -> M4
public class AsignadorHeuristico
{
    private readonly ModuloElegibilidad _m1 = new();
    private readonly ModuloEstimador _m2 = new();
    private readonly ModuloEvaluador _m3;
    private readonly ModuloCapacidad _m4 = new();

    public AsignadorHeuristico(ConfiguracionHeuristica? config = null)
    {
        _m3 = new ModuloEvaluador(config ?? new ConfiguracionHeuristica(), _m2);
    }

    // Opciones ordenadas con su tiempo estimado, para mostrarlas al cliente
    public List<Opcion> Recomendar(Pedido pedido, IEnumerable<Restaurante> restaurantes)
        => _m3.Evaluar(pedido, _m1.ObtenerElegibles(pedido, restaurantes));

    public Resultado Asignar(Pedido pedido, IEnumerable<Restaurante> restaurantes)
        => _m4.Decidir(pedido, Recomendar(pedido, restaurantes));
}

// Método de comparación: orden de llegada, primer restaurante con cupo, sin mirar la carga
public class AsignadorFcfs
{
    private readonly ModuloEstimador _estimador = new();

    public Resultado Asignar(Pedido pedido, IEnumerable<Restaurante> restaurantes)
    {
        var elegibles = restaurantes
            .Where(r => r.Disponible && r.OfreceProducto(pedido.Producto))
            .OrderBy(r => r.Id)
            .ToList();

        if (elegibles.Count == 0)
            return Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0,
                "Ningún restaurante disponible ofrece el producto");

        var elegido = elegibles.FirstOrDefault(r => r.TieneCapacidad);
        if (elegido == null)
            return Resultado.Crear(pedido, EstadoPedido.EnEspera, null, 0,
                "Ningún restaurante tiene capacidad: el pedido espera");

        double tiempo = _estimador.EstimarTiempo(elegido, pedido.Producto);
        elegido.PedidosActivos++;
        return Resultado.Crear(pedido, EstadoPedido.Asignado, elegido, tiempo, "Asignado (FCFS)");
    }
}
