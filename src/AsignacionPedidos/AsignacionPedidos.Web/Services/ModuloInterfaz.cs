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

// M6: Interfaz entre la aplicación web, el método de asignación y las BD (REQ-07)
public class ModuloInterfaz
{
    private readonly ModuloConfiguracion _configService;
    private readonly RepositorioPedidosHibrido _repoHibrido;
    private readonly AsignadorHeuristico _asignador;
    private int _contadorPedidos = 1;

    public List<Restaurante> Restaurantes { get; private set; } = new();
    public List<Resultado> HistorialPedidos { get; private set; } = new();

    public ModuloInterfaz(ModuloConfiguracion configService, RepositorioPedidosHibrido repoHibrido)
    {
        _configService = configService;
        _repoHibrido = repoHibrido;
        _asignador = new AsignadorHeuristico(_configService.ConfiguracionActual);
        RefrescarDesdeBases();
    }

    public void RefrescarDesdeBases()
    {
        Restaurantes = _repoHibrido.ObtenerRestaurantesCompletos();
        HistorialPedidos = _repoHibrido.ObtenerHistorialReciente(20);
        if (HistorialPedidos.Count > 0)
            _contadorPedidos = HistorialPedidos.Max(h => h.PedidoId) + 1;
    }

    public string ObtenerLogoRestaurante(int restauranteId) =>
        _repoHibrido.LogosPorRestaurante.TryGetValue(restauranteId, out var logo) ? logo : "";

    public string ObtenerImagenProducto(int restauranteId, string producto) =>
        _repoHibrido.ImagenesPorRestauranteProducto.TryGetValue(restauranteId, out var map) &&
        map.TryGetValue(producto, out var img)
            ? img
            : "";

    public decimal? ObtenerPrecioProducto(int restauranteId, string producto) =>
        _repoHibrido.PreciosPorRestauranteProducto.TryGetValue(restauranteId, out var map) &&
        map.TryGetValue(producto, out var precio) && precio > 0
            ? precio
            : null;

    public List<string> ObtenerCatalogoProductos() =>
        Restaurantes.SelectMany(r => r.TiemposPreparacion.Keys).Distinct().OrderBy(p => p).ToList();

    public List<Opcion> ConsultarOpciones(string producto)
    {
        Restaurantes = _repoHibrido.ObtenerRestaurantesCompletos();
        _asignador.ActualizarConfiguracion(_configService.ConfiguracionActual);
        var pedidoTemporal = new Pedido { Producto = producto };
        return _asignador.Recomendar(pedidoTemporal, Restaurantes);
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
        Restaurantes = _repoHibrido.ObtenerRestaurantesCompletos();
        _asignador.ActualizarConfiguracion(_configService.ConfiguracionActual);
        var asignadorTemporal = new AsignadorHeuristico(_configService.ConfiguracionActual);
        var pedido = new Pedido
        {
            Id = _contadorPedidos++,
            Producto = producto,
            RestauranteElegidoId = restauranteElegidoId
        };

        var resultado = asignadorTemporal.Asignar(pedido, Restaurantes);

        _repoHibrido.GuardarResultadoPedido(pedido, resultado);
        RefrescarDesdeBases();

        return resultado;
    }

    public void LiberarPedido(int restauranteId)
    {
        _repoHibrido.LiberarPedidoEnDb(restauranteId);
        ReasignarEnEsperaTrasLiberar(restauranteId);
        RefrescarDesdeBases();
    }

    public void ActualizarConfiguracionRestaurante(
        int restauranteId,
        int capacidadMaxima,
        bool disponible,
        Dictionary<string, int>? nuevosTiempos = null,
        Dictionary<string, decimal>? nuevosPrecios = null,
        Dictionary<string, string>? nuevasImagenesProductos = null,
        string? nuevoLogoDataUrl = null)
    {
        _repoHibrido.ActualizarCatalogoYEstadoRestaurante(
            restauranteId,
            capacidadMaxima,
            disponible,
            nuevosTiempos,
            nuevosPrecios,
            nuevasImagenesProductos,
            nuevoLogoDataUrl);

        ReasignarEnEsperaTrasLiberar(restauranteId);
        RefrescarDesdeBases();
    }

    public List<ComandaCocina> ObtenerComandasActivas(int restauranteId) =>
        _repoHibrido.ObtenerComandasActivasPorRestaurante(restauranteId);

    public bool DespacharComanda(int restauranteId, int pedidoId)
    {
        var despachado = _repoHibrido.DespacharComandaEnDb(restauranteId, pedidoId);
        if (despachado)
        {
            ReasignarEnEsperaTrasLiberar(restauranteId);
            RefrescarDesdeBases();
        }
        return despachado;
    }

    private void ReasignarEnEsperaTrasLiberar(int restauranteId)
    {
        var localesActualizados = _repoHibrido.ObtenerRestaurantesCompletos();
        var pedidosEnEspera = _repoHibrido.ObtenerPedidosEnEsperaFifo();
        if (pedidosEnEspera.Count == 0) return;

        // Reevalúa los pedidos EnEspera desde PostgreSQL en orden FIFO (sobrevive reinicios
        // de la app y evita bloqueo en cabeza si el primero espera por un local específico).
        var evaluadorCola = new AsignadorHeuristico(_configService.ConfiguracionActual);

        foreach (var pedido in pedidosEnEspera)
        {
            if (string.IsNullOrWhiteSpace(pedido.Producto)) continue;

            var resultado = evaluadorCola.Asignar(pedido, localesActualizados);
            if (resultado.Estado == EstadoPedido.Asignado || resultado.Estado == EstadoPedido.SinOpciones)
            {
                resultado.PedidoId = pedido.Id;
                _repoHibrido.ActualizarPedidoEnEsperaEnDb(resultado);
            }
        }
    }
}