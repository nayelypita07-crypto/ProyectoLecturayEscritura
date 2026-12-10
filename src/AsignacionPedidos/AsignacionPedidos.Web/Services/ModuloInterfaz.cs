using AsignacionPedidos;

namespace AsignacionPedidos.Web.Services;

public record EvaluacionClienteItem(
    Restaurante Restaurante,
    bool EsElegible,
    string MotivoNoElegible,
    double TiempoEstimado,
    double Carga,
    double Puntaje,
    int Ranking
);

// M6: Interfaz entre la aplicación web y el método de asignación (REQ-07)
public class ModuloInterfaz
{
    private readonly ModuloConfiguracion _configService;
    private int _contadorPedidos = 1;

    public List<Restaurante> Restaurantes { get; }
    public List<Resultado> HistorialPedidos { get; } = new();

    public ModuloInterfaz(ModuloConfiguracion configService)
    {
        _configService = configService;

        Restaurantes = new List<Restaurante>
        {
            new()
            {
                Id = 1,
                Nombre = "La Parrilla Express",
                Disponible = true,
                CapacidadMaxima = 4,
                PedidosActivos = 1,
                TiemposPreparacion = new() { ["Hamburguesa"] = 12, ["Papas"] = 6, ["Combo"] = 18 }
            },
            new()
            {
                Id = 2,
                Nombre = "Burger & Grill",
                Disponible = true,
                CapacidadMaxima = 3,
                PedidosActivos = 2,
                TiemposPreparacion = new() { ["Hamburguesa"] = 10, ["Pizza"] = 20, ["Combo"] = 15 }
            },
            new()
            {
                Id = 3,
                Nombre = "Pizzería Napolitana",
                Disponible = true,
                CapacidadMaxima = 5,
                PedidosActivos = 0,
                TiemposPreparacion = new() { ["Pizza"] = 14, ["Papas"] = 8 }
            }
        };
    }

    public List<string> ObtenerCatalogoProductos() =>
        Restaurantes.SelectMany(r => r.TiemposPreparacion.Keys).Distinct().OrderBy(p => p).ToList();

    public List<Opcion> ConsultarOpciones(string producto)
    {
        var asignador = new AsignadorHeuristico(_configService.ConfiguracionActual);
        var pedidoTemporal = new Pedido { Producto = producto };
        return asignador.Recomendar(pedidoTemporal, Restaurantes);
    }

    public List<EvaluacionClienteItem> ObtenerVistaCompletaCliente(string producto)
    {
        var elegiblesOrdenadas = ConsultarOpciones(producto);
        var resultado = new List<EvaluacionClienteItem>();

        int rank = 1;
        foreach (var op in elegiblesOrdenadas)
        {
            resultado.Add(new EvaluacionClienteItem(
                op.Restaurante, true, "", op.TiempoEstimado, op.Carga, op.Puntaje, rank++));
        }

        foreach (var r in Restaurantes.Where(r => !elegiblesOrdenadas.Any(e => e.Restaurante.Id == r.Id)))
        {
            string motivo = !r.Disponible ? "Local cerrado temporalmente" : "No ofrece este producto";
            resultado.Add(new EvaluacionClienteItem(r, false, motivo, 0, r.Carga, 0, 0));
        }

        return resultado;
    }

    public Resultado ConfirmarPedido(string producto, int? restauranteElegidoId)
    {
        var asignador = new AsignadorHeuristico(_configService.ConfiguracionActual);
        var pedido = new Pedido
        {
            Id = _contadorPedidos++,
            Producto = producto,
            RestauranteElegidoId = restauranteElegidoId
        };

        var resultado = asignador.Asignar(pedido, Restaurantes);
        HistorialPedidos.Insert(0, resultado);
        return resultado;
    }

    public void LiberarPedido(int restauranteId)
    {
        var rest = Restaurantes.FirstOrDefault(r => r.Id == restauranteId);
        if (rest != null && rest.PedidosActivos > 0)
            rest.PedidosActivos--;
    }

    public void ActualizarConfiguracionRestaurante(
        int restauranteId,
        int capacidadMaxima,
        bool disponible,
        Dictionary<string, int>? nuevosTiempos = null)
    {
        var rest = Restaurantes.FirstOrDefault(r => r.Id == restauranteId);
        if (rest == null) return;

        if (capacidadMaxima >= 1)
        {
            rest.CapacidadMaxima = capacidadMaxima;
            if (rest.PedidosActivos > rest.CapacidadMaxima)
                rest.PedidosActivos = rest.CapacidadMaxima;
        }

        rest.Disponible = disponible;

        if (nuevosTiempos != null)
        {
            foreach (var kv in nuevosTiempos)
            {
                if (rest.TiemposPreparacion.ContainsKey(kv.Key) && kv.Value >= 1)
                    rest.TiemposPreparacion[kv.Key] = kv.Value;
            }
        }
    }
}