using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace AsignacionPedidos;

// Heurística multiobjetivo: M1 → M3 (usa M2) → M4
public class AsignadorHeuristico
{
    private readonly ModuloElegibilidad _m1 = new();
    private readonly ModuloEstimador    _m2 = new();
    private readonly ModuloEvaluador    _m3;
    private readonly ModuloCapacidad    _m4 = new();
    private readonly IReloj             _reloj;

    public ModuloCapacidad ModuloCapacidad => _m4;

    public AsignadorHeuristico(ConfiguracionHeuristica? config = null, IReloj? reloj = null)
    {
        _m3    = new ModuloEvaluador(config ?? new ConfiguracionHeuristica(), _m2);
        _reloj = reloj ?? RelojReal.Instancia;
    }

    public List<Opcion> Recomendar(Pedido pedido, IEnumerable<Restaurante> restaurantes)
        => _m3.Evaluar(pedido, _m1.ObtenerElegibles(pedido, restaurantes));

    public Resultado Asignar(Pedido pedido, IEnumerable<Restaurante> restaurantes)
    {
        // Registra hora de ingreso si no fue establecida aún
        if (pedido.HoraIngresoMin == 0)
            pedido.HoraIngresoMin = _reloj.AhoraEnMinutos;

        var restaurantesList = restaurantes.ToList();

        // Cronómetro cubre el método completo (M1 + M3 + M4)
        var sw = Stopwatch.StartNew();
        var elegibles = _m1.ObtenerElegibles(pedido, restaurantesList);
        var opciones  = _m3.Evaluar(pedido, elegibles);
        var resultado = _m4.Decidir(pedido, opciones, restaurantesList);
        sw.Stop();

        resultado.TiempoEjecucionNs = (long)(sw.ElapsedTicks * 1_000_000_000.0 / Stopwatch.Frequency);
        return resultado;
    }

    /// <summary>
    /// Libera un slot y reasigna todos los pedidos de la cola que puedan entrar ahora, en FIFO.
    /// </summary>
    public List<Resultado> LiberarYReasignar(int restauranteId, IEnumerable<Restaurante> restaurantes)
        => _m4.LiberarYReasignar(restauranteId, restaurantes, _m1, _m3, _reloj);
}

// FCFS: orden de llegada, primer restaurante con cupo, sin evaluar carga.
public class AsignadorFcfs
{
    private readonly ModuloElegibilidad _m1        = new();
    private readonly ModuloEstimador    _estimador = new();
    private readonly LinkedList<Pedido> _colaEspera = new();
    private readonly HashSet<int>       _pedidosRegistrados = new();
    private readonly IReloj             _reloj;

    public IReadOnlyCollection<Pedido> ColaEspera => _colaEspera;

    public AsignadorFcfs(IReloj? reloj = null)
    {
        _reloj = reloj ?? RelojReal.Instancia;
    }

    public Resultado Asignar(Pedido pedido, IEnumerable<Restaurante> restaurantes)
    {
        if (_pedidosRegistrados.Contains(pedido.Id))
            throw new InvalidOperationException(
                $"El pedido con Id={pedido.Id} ya fue procesado o está en cola.");

        // Registra hora de ingreso si no fue establecida aún
        if (pedido.HoraIngresoMin == 0)
            pedido.HoraIngresoMin = _reloj.AhoraEnMinutos;

        // Cronómetro cubre el método completo
        var sw = Stopwatch.StartNew();
        var restaurantesList = restaurantes.ToList();

        var elegibles = _m1.ObtenerElegibles(pedido, restaurantesList)
                           .OrderBy(r => r.Id)
                           .ToList();

        if (elegibles.Count == 0)
        {
            sw.Stop();
            string motivo = ResolverMotivoSinElegibles(pedido, restaurantesList);
            _pedidosRegistrados.Add(pedido.Id);
            return Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0, motivo,
                (long)(sw.ElapsedTicks * 1_000_000_000.0 / Stopwatch.Frequency));
        }

        if (pedido.RestauranteElegidoId.HasValue)
        {
            var preferido = elegibles.FirstOrDefault(r => r.Id == pedido.RestauranteElegidoId.Value);

            if (preferido == null)
            {
                sw.Stop();
                string motivo = ResolverMotivoRestauranteNoElegible(
                    pedido.RestauranteElegidoId.Value, restaurantesList,
                    pedido.ProductosEfectivos);
                _pedidosRegistrados.Add(pedido.Id);
                return Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0, motivo,
                    (long)(sw.ElapsedTicks * 1_000_000_000.0 / Stopwatch.Frequency));
            }

            double tiempoElegido = _estimador.EstimarTiempo(preferido, pedido.ProductosEfectivos);

            if (!preferido.TieneCapacidad)
            {
                sw.Stop();
                _colaEspera.AddLast(pedido);
                _pedidosRegistrados.Add(pedido.Id);
                return Resultado.Crear(pedido, EstadoPedido.EnEspera, preferido, tiempoElegido,
                    "El restaurante elegido está lleno: pedido en cola de espera (FCFS)",
                    (long)(sw.ElapsedTicks * 1_000_000_000.0 / Stopwatch.Frequency));
            }

            preferido.PedidosActivos++;
            sw.Stop();
            _pedidosRegistrados.Add(pedido.Id);
            return Resultado.Crear(pedido, EstadoPedido.Asignado, preferido, tiempoElegido,
                "Asignado (FCFS, restaurante elegido)",
                (long)(sw.ElapsedTicks * 1_000_000_000.0 / Stopwatch.Frequency));
        }

        var elegido = elegibles.FirstOrDefault(r => r.TieneCapacidad);

        if (elegido == null)
        {
            double tiempoRef = _estimador.EstimarTiempo(elegibles[0], pedido.ProductosEfectivos);
            sw.Stop();
            _colaEspera.AddLast(pedido);
            _pedidosRegistrados.Add(pedido.Id);
            return Resultado.Crear(pedido, EstadoPedido.EnEspera, null, tiempoRef,
                "Ningún restaurante tiene capacidad: pedido en cola de espera (FCFS)",
                (long)(sw.ElapsedTicks * 1_000_000_000.0 / Stopwatch.Frequency));
        }

        double tiempo = _estimador.EstimarTiempo(elegido, pedido.ProductosEfectivos);
        elegido.PedidosActivos++;
        sw.Stop();
        _pedidosRegistrados.Add(pedido.Id);
        return Resultado.Crear(pedido, EstadoPedido.Asignado, elegido, tiempo,
            "Asignado (FCFS)",
            (long)(sw.ElapsedTicks * 1_000_000_000.0 / Stopwatch.Frequency));
    }

    public List<Resultado> LiberarYReasignar(int restauranteId, IEnumerable<Restaurante> restaurantes)
    {
        var restaurantesList = restaurantes.ToList();
        var restaurante = restaurantesList.FirstOrDefault(r => r.Id == restauranteId);

        if (restaurante == null)
            throw new ArgumentException(
                $"No existe ningún restaurante con Id={restauranteId}.", nameof(restauranteId));

        if (restaurante.PedidosActivos > 0)
            restaurante.PedidosActivos--;

        var resultados = new List<Resultado>();
        if (_colaEspera.Count == 0) return resultados;

        var nodo = _colaEspera.First;
        while (nodo != null)
        {
            var pedido    = nodo.Value;
            var siguiente = nodo.Next;

            var elegibles = _m1.ObtenerElegibles(pedido, restaurantesList)
                               .OrderBy(r => r.Id)
                               .ToList();

            // BUG-FIX #1: restaurante elegido desaparecio (cerrado o sin producto),
            // aunque otros restaurantes sigan disponibles.
            bool elegidoDesaparecio = pedido.RestauranteElegidoId.HasValue &&
                !elegibles.Any(r => r.Id == pedido.RestauranteElegidoId.Value);

            if (elegidoDesaparecio)
            {
                _colaEspera.Remove(nodo);
                _pedidosRegistrados.Remove(pedido.Id);
                string motivo = ResolverMotivoRestauranteNoElegible(
                    pedido.RestauranteElegidoId!.Value, restaurantesList,
                    pedido.ProductosEfectivos);
                _pedidosRegistrados.Add(pedido.Id);
                // Tiempo de espera en minutos (misma unidad que TiempoEstimado)
                double esperaMin = _reloj.AhoraEnMinutos - pedido.HoraIngresoMin;
                resultados.Add(Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0, motivo,
                    0, esperaMin));
                nodo = siguiente;
                continue;
            }

            bool puedeAsignarse = elegibles.Any(r =>
                (!pedido.RestauranteElegidoId.HasValue && r.TieneCapacidad) ||
                (pedido.RestauranteElegidoId.HasValue
                    && r.Id == pedido.RestauranteElegidoId.Value
                    && r.TieneCapacidad));

            if (puedeAsignarse)
            {
                // BUG-FIX #5: saca de la cola SOLO si Asignar tiene éxito.
                _colaEspera.Remove(nodo);
                _pedidosRegistrados.Remove(pedido.Id);
                try
                {
                    // Preserva la hora de ingreso original antes de llamar a Asignar,
                    // que podría sobreescribirla si el campo fuera 0.
                    double horaIngresoOriginal = pedido.HoraIngresoMin;
                    var resultado = Asignar(pedido, restaurantesList);
                    // Sobrescribe con la espera real (en minutos), misma unidad que TiempoEstimado
                    resultado.TiempoEsperaEnColaMin = _reloj.AhoraEnMinutos - horaIngresoOriginal;
                    resultados.Add(resultado);
                }
                catch
                {
                    _colaEspera.AddFirst(pedido);
                    _pedidosRegistrados.Add(pedido.Id);
                    throw;
                }
            }

            nodo = siguiente;
        }

        return resultados;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static string ResolverMotivoSinElegibles(Pedido pedido, List<Restaurante> todos)
    {
        if (!todos.Any()) return "No hay restaurantes registrados";

        var productos = pedido.ProductosEfectivos;
        bool algunoCerrado     = todos.Any(r => !r.Disponible);
        bool algunoSinProducto = todos.Any(r => r.Disponible && !productos.All(p => r.OfreceProducto(p)));

        if (algunoCerrado && algunoSinProducto)
            return "No hay restaurantes elegibles: algunos están cerrados y otros no ofrecen el/los producto(s)";
        if (algunoCerrado)
            return "No hay restaurantes elegibles: todos los disponibles están cerrados";
        return "No hay restaurantes elegibles: ninguno ofrece el/los producto(s) del pedido";
    }

    private static string ResolverMotivoRestauranteNoElegible(
        int elegidoId, List<Restaurante> todos, IReadOnlyList<string> productos)
    {
        var r = todos.FirstOrDefault(x => x.Id == elegidoId);
        if (r == null)   return $"El restaurante elegido (Id={elegidoId}) no existe";
        if (!r.Disponible) return $"El restaurante elegido '{r.Nombre}' está cerrado";
        return $"El restaurante elegido '{r.Nombre}' no ofrece el/los producto(s) del pedido";
    }
}
