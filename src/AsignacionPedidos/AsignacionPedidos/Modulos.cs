using System.Collections.Generic;
using System.Linq;

namespace AsignacionPedidos;

// M1: restaurantes que ofrecen el producto y están disponibles (REQ-01)
public class ModuloElegibilidad
{
    public List<Restaurante> ObtenerElegibles(Pedido pedido, IEnumerable<Restaurante> restaurantes)
        => restaurantes
            .Where(r => r.Disponible && r.OfreceProducto(pedido.Producto))
            .ToList();
}

// M2: tiempo estimado según el producto y la carga vigente (REQ-04)
public class ModuloEstimador
{
    public double EstimarTiempo(Restaurante restaurante, string producto)
    {
        double tiempoBase = restaurante.TiemposPreparacion[producto];
        return tiempoBase * (1 + restaurante.Carga);
    }
}

// M3: puntaje multiobjetivo y orden de los restaurantes (REQ-02)
public class ModuloEvaluador
{
    private readonly ConfiguracionHeuristica _config;
    private readonly ModuloEstimador _estimador;

    public ModuloEvaluador(ConfiguracionHeuristica config, ModuloEstimador estimador)
    {
        _config = config;
        _estimador = estimador;
    }

    public List<Opcion> Evaluar(Pedido pedido, List<Restaurante> elegibles)
    {
        if (elegibles.Count == 0) return new List<Opcion>();

        var opciones = elegibles.Select(r => new Opcion
        {
            Restaurante = r,
            TiempoEstimado = _estimador.EstimarTiempo(r, pedido.Producto),
            Carga = r.Carga
        }).ToList();

        double maxTiempo = opciones.Max(o => o.TiempoEstimado);
        foreach (var o in opciones)
        {
            double tiempoNormalizado = maxTiempo == 0 ? 0 : o.TiempoEstimado / maxTiempo;
            o.Puntaje = _config.PesoTiempo * tiempoNormalizado + _config.PesoCarga * o.Carga;
        }

        return opciones.OrderBy(o => o.Puntaje).ThenBy(o => o.Restaurante.Id).ToList();
    }
}

// M4: respeta la elección del cliente, la capacidad y la cola de espera (REQ-03)
public class ModuloCapacidad
{
    public Resultado Decidir(Pedido pedido, List<Opcion> opciones)
    {
        if (opciones.Count == 0)
            return Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0,
                "Ningún restaurante disponible ofrece el producto");

        Opcion? elegida = null;

        if (pedido.RestauranteElegidoId.HasValue)
        {
            var preferida = opciones.FirstOrDefault(o => o.Restaurante.Id == pedido.RestauranteElegidoId.Value);
            if (preferida != null)
            {
                if (!preferida.Restaurante.TieneCapacidad)
                    return Resultado.Crear(pedido, EstadoPedido.EnEspera, preferida.Restaurante,
                        preferida.TiempoEstimado, "El restaurante elegido está lleno: el pedido espera");
                elegida = preferida;
            }
        }

        elegida ??= opciones.FirstOrDefault(o => o.Restaurante.TieneCapacidad);

        if (elegida == null)
            return Resultado.Crear(pedido, EstadoPedido.EnEspera, null, opciones[0].TiempoEstimado,
                "Ningún restaurante tiene capacidad: el pedido espera");

        elegida.Restaurante.PedidosActivos++;
        return Resultado.Crear(pedido, EstadoPedido.Asignado, elegida.Restaurante,
            elegida.TiempoEstimado, "Asignado");
    }
}
