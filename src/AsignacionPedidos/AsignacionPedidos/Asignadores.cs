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
    private ModuloEvaluador             _m3;
    private readonly ModuloCapacidad    _m4 = new();
    private readonly IReloj             _reloj;

    public ModuloCapacidad ModuloCapacidad => _m4;

    public AsignadorHeuristico(ConfiguracionHeuristica? config = null, IReloj? reloj = null)
    {
        _m3    = new ModuloEvaluador(config ?? new ConfiguracionHeuristica(), _m2);
        _reloj = reloj ?? RelojReal.Instancia;
    }

    public void ActualizarConfiguracion(ConfiguracionHeuristica config)
    {
        if (config == null) throw new ArgumentNullException(nameof(config));
        _m3 = new ModuloEvaluador(config, _m2);
    }

    public List<Opcion> Recomendar(Pedido pedido, IEnumerable<Restaurante> restaurantes)
        => _m3.Evaluar(pedido, _m1.ObtenerElegibles(pedido, restaurantes));

    public Resultado Asignar(Pedido pedido, IEnumerable<Restaurante> restaurantes)
    {
        // Valida el pedido ANTES de registrar la hora: si lanza, no queda hora huérfana.
        _ = pedido.ProductosEfectivos; // lanza ArgumentException si no hay producto(s)

        // Registra la hora de ingreso internamente (no modifica el objeto Pedido)
        _m4.RegistrarIngreso(pedido.Id, _reloj.AhoraEnMinutos);

        var restaurantesList = restaurantes.ToList();

        // Cronómetro cubre el método completo: M1 + M3 + M4
        var sw = Stopwatch.StartNew();
        var elegibles = _m1.ObtenerElegibles(pedido, restaurantesList);
        var opciones  = _m3.Evaluar(pedido, elegibles);
        var resultado = _m4.Decidir(pedido, opciones, restaurantesList);
        sw.Stop();

        resultado.TiempoEjecucionNs = Utilidades.TicksANs(sw.ElapsedTicks);
        return resultado;
    }

    /// <summary>
    /// Libera un slot y reasigna todos los pedidos de la cola que puedan entrar ahora, en FIFO.
    /// </summary>
    public List<Resultado> LiberarYReasignar(int restauranteId, IEnumerable<Restaurante> restaurantes)
        => _m4.LiberarYReasignar(restauranteId, restaurantes, _m1, _m3, _reloj);
}

// FCFS: orden de llegada, primer restaurante con cupo, sin evaluar carga.
// Tiene su propia cola para que la comparación del Sprint 4 sea justa.
public class AsignadorFcfs
{
    private readonly ModuloElegibilidad      _m1        = new();
    private readonly ModuloEstimador         _estimador = new();
    private readonly LinkedList<Pedido>      _colaEspera = new();
    private readonly HashSet<int>            _pedidosRegistrados = new();
    private readonly Dictionary<int, double> _horasIngreso = new();
    private readonly IReloj                  _reloj;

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

        // Valida el pedido ANTES de registrar la hora: si lanza, no queda hora huérfana.
        _ = pedido.ProductosEfectivos; // lanza ArgumentException si no hay producto(s)

        // Registra la hora de ingreso internamente (no modifica el objeto Pedido)
        _horasIngreso.TryAdd(pedido.Id, _reloj.AhoraEnMinutos);

        return AsignarInterno(pedido, restaurantes.ToList(), esperaEnColaMin: 0);
    }

    // Construye el Resultado con la espera real desde el principio, garantizando que
    // DentroDelSLA se calcula correctamente sin necesidad de sobrescribir después.
    private Resultado AsignarInterno(Pedido pedido, List<Restaurante> restaurantesList,
        double esperaEnColaMin)
    {
        var sw = Stopwatch.StartNew();

        var elegibles = _m1.ObtenerElegibles(pedido, restaurantesList)
                           .OrderBy(r => r.Id)
                           .ToList();

        if (elegibles.Count == 0)
        {
            sw.Stop();
            string motivo = ResolverMotivoSinElegibles(pedido, restaurantesList);
            // SinOpciones no queda en _pedidosRegistrados: permite reintentar con el mismo Id.
            _horasIngreso.Remove(pedido.Id);
            return Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0, motivo,
                Utilidades.TicksANs(sw.ElapsedTicks), esperaEnColaMin);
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
                // SinOpciones: no registra ni deja hora de ingreso huérfana.
                _horasIngreso.Remove(pedido.Id);
                return Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0, motivo,
                    Utilidades.TicksANs(sw.ElapsedTicks), esperaEnColaMin);
            }

            double tiempoElegido = _estimador.EstimarTiempo(preferido, pedido.ProductosEfectivos);

            if (!preferido.TieneCapacidad)
            {
                sw.Stop();
                _colaEspera.AddLast(pedido);
                _pedidosRegistrados.Add(pedido.Id);
                return Resultado.Crear(pedido, EstadoPedido.EnEspera, preferido, tiempoElegido,
                    "El restaurante elegido está lleno: pedido en cola de espera (FCFS)",
                    Utilidades.TicksANs(sw.ElapsedTicks), esperaEnColaMin);
            }

            preferido.PedidosActivos++;
            sw.Stop();
            _pedidosRegistrados.Add(pedido.Id);
            return Resultado.Crear(pedido, EstadoPedido.Asignado, preferido, tiempoElegido,
                "Asignado (FCFS, restaurante elegido)",
                Utilidades.TicksANs(sw.ElapsedTicks), esperaEnColaMin);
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
                Utilidades.TicksANs(sw.ElapsedTicks), esperaEnColaMin);
        }

        double tiempo = _estimador.EstimarTiempo(elegido, pedido.ProductosEfectivos);
        elegido.PedidosActivos++;
        sw.Stop();
        _pedidosRegistrados.Add(pedido.Id);
        return Resultado.Crear(pedido, EstadoPedido.Asignado, elegido, tiempo,
            "Asignado (FCFS)", Utilidades.TicksANs(sw.ElapsedTicks), esperaEnColaMin);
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

            var sw = Stopwatch.StartNew();
            var elegibles = _m1.ObtenerElegibles(pedido, restaurantesList)
                               .OrderBy(r => r.Id)
                               .ToList();

            double horaIngreso = ObtenerHoraIngreso(pedido.Id);
            double esperaMin   = _reloj.AhoraEnMinutos - horaIngreso;

            bool elegidoDesaparecio = pedido.RestauranteElegidoId.HasValue &&
                !elegibles.Any(r => r.Id == pedido.RestauranteElegidoId.Value);

            bool sinElegiblesYSinPreferencia = !pedido.RestauranteElegidoId.HasValue
                && elegibles.Count == 0;

            if (elegidoDesaparecio || sinElegiblesYSinPreferencia)
            {
                sw.Stop();
                _colaEspera.Remove(nodo);
                _pedidosRegistrados.Remove(pedido.Id);
                _horasIngreso.Remove(pedido.Id);

                string motivo = elegidoDesaparecio
                    ? ResolverMotivoRestauranteNoElegible(
                        pedido.RestauranteElegidoId!.Value, restaurantesList,
                        pedido.ProductosEfectivos)
                    : ResolverMotivoSinElegibles(pedido, restaurantesList);

                resultados.Add(Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0, motivo,
                    Utilidades.TicksANs(sw.ElapsedTicks), esperaMin));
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
                _colaEspera.Remove(nodo);
                _pedidosRegistrados.Remove(pedido.Id);
                _horasIngreso.Remove(pedido.Id);
                // Si AsignarInterno lanza, el pedido ya salió de la cola y los resultados
                // acumulados hasta aquí se devuelven al caller sin corrupción.
                resultados.Add(AsignarInterno(pedido, restaurantesList, esperaMin));
            }
            else
            {
                sw.Stop();
            }

            nodo = siguiente;
        }

        return resultados;
    }

    private double ObtenerHoraIngreso(int pedidoId)
    {
        if (!_horasIngreso.TryGetValue(pedidoId, out var h))
            throw new InvalidOperationException(
                $"No se encontró hora de ingreso para el pedido Id={pedidoId}. " +
                "Asegúrate de llamar a Asignar antes de procesar el pedido.");
        return h;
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
            return "No hay restaurantes elegibles: todos los restaurantes están cerrados";
        return "No hay restaurantes elegibles: ninguno ofrece el/los producto(s) del pedido";
    }

    private static string ResolverMotivoRestauranteNoElegible(
        int elegidoId, List<Restaurante> todos, IReadOnlyList<string> productos)
    {
        var r = todos.FirstOrDefault(x => x.Id == elegidoId);
        if (r == null)     return $"El restaurante elegido (Id={elegidoId}) no existe";
        if (!r.Disponible) return $"El restaurante elegido '{r.Nombre}' está cerrado";
        return $"El restaurante elegido '{r.Nombre}' no ofrece el/los producto(s) del pedido";
    }
}
