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

    public ModuloCapacidad ModuloCapacidad => _m4;

    public AsignadorHeuristico(ConfiguracionHeuristica? config = null)
    {
        _m3 = new ModuloEvaluador(config ?? new ConfiguracionHeuristica(), _m2);
    }

    // Opciones ordenadas para mostrarlas al cliente antes de confirmar
    public List<Opcion> Recomendar(Pedido pedido, IEnumerable<Restaurante> restaurantes)
        => _m3.Evaluar(pedido, _m1.ObtenerElegibles(pedido, restaurantes));

    public Resultado Asignar(Pedido pedido, IEnumerable<Restaurante> restaurantes)
    {
        var restaurantesList = restaurantes.ToList();
        var sw = Stopwatch.StartNew();
        var elegibles = _m1.ObtenerElegibles(pedido, restaurantesList);
        var opciones  = _m3.Evaluar(pedido, elegibles);
        sw.Stop();
        return _m4.Decidir(pedido, opciones, restaurantesList,
            tiempoEjecucionNs: sw.ElapsedTicks * 100);
    }

    /// <summary>
    /// Libera un slot en el restaurante indicado y reasigna todos los pedidos de la cola
    /// que puedan ser procesados ahora, en orden FIFO.
    /// </summary>
    /// <returns>Lista de resultados (uno por pedido procesado). Vacía si la cola no tenía candidatos.</returns>
    public List<Resultado> LiberarYReasignar(int restauranteId, IEnumerable<Restaurante> restaurantes)
        => _m4.LiberarYReasignar(restauranteId, restaurantes, _m1, _m3);
}

// FCFS: orden de llegada, primer restaurante con cupo, sin evaluar carga.
// Tiene su propia cola para que la comparación del Sprint 4 sea justa.
public class AsignadorFcfs
{
    private readonly ModuloElegibilidad _m1        = new();
    private readonly ModuloEstimador    _estimador = new();
    private readonly LinkedList<Pedido> _colaEspera = new();
    private readonly HashSet<int>       _pedidosRegistrados = new();

    public IReadOnlyCollection<Pedido> ColaEspera => _colaEspera;

    public Resultado Asignar(Pedido pedido, IEnumerable<Restaurante> restaurantes)
    {
        if (_pedidosRegistrados.Contains(pedido.Id))
            throw new InvalidOperationException(
                $"El pedido con Id={pedido.Id} ya fue procesado o está en cola.");

        var sw = Stopwatch.StartNew();
        var restaurantesList = restaurantes.ToList();

        // Reutiliza M1 (evita duplicar la lógica de elegibilidad)
        var elegibles = _m1.ObtenerElegibles(pedido, restaurantesList)
                           .OrderBy(r => r.Id)
                           .ToList();

        if (elegibles.Count == 0)
        {
            sw.Stop();
            string motivo = ResolverMotivoSinElegibles(pedido, restaurantesList);
            _pedidosRegistrados.Add(pedido.Id);
            return Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0, motivo,
                sw.ElapsedTicks * 100);
        }

        // Respeta la preferencia del cliente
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
                    sw.ElapsedTicks * 100);
            }

            double tiempoElegido = _estimador.EstimarTiempo(preferido, pedido.ProductosEfectivos);

            if (!preferido.TieneCapacidad)
            {
                sw.Stop();
                _colaEspera.AddLast(pedido);
                _pedidosRegistrados.Add(pedido.Id);
                return Resultado.Crear(pedido, EstadoPedido.EnEspera, preferido, tiempoElegido,
                    "El restaurante elegido está lleno: pedido en cola de espera (FCFS)",
                    sw.ElapsedTicks * 100);
            }

            preferido.PedidosActivos++;
            sw.Stop();
            _pedidosRegistrados.Add(pedido.Id);
            return Resultado.Crear(pedido, EstadoPedido.Asignado, preferido, tiempoElegido,
                "Asignado (FCFS, restaurante elegido)", sw.ElapsedTicks * 100);
        }

        // Sin preferencia: primer restaurante con cupo en orden de Id
        var elegido = elegibles.FirstOrDefault(r => r.TieneCapacidad);

        if (elegido == null)
        {
            double tiempoRef = _estimador.EstimarTiempo(elegibles[0], pedido.ProductosEfectivos);
            sw.Stop();
            _colaEspera.AddLast(pedido);
            _pedidosRegistrados.Add(pedido.Id);
            return Resultado.Crear(pedido, EstadoPedido.EnEspera, null, tiempoRef,
                "Ningún restaurante tiene capacidad: pedido en cola de espera (FCFS)",
                sw.ElapsedTicks * 100);
        }

        double tiempo = _estimador.EstimarTiempo(elegido, pedido.ProductosEfectivos);
        elegido.PedidosActivos++;
        sw.Stop();
        _pedidosRegistrados.Add(pedido.Id);
        return Resultado.Crear(pedido, EstadoPedido.Asignado, elegido, tiempo,
            "Asignado (FCFS)", sw.ElapsedTicks * 100);
    }

    /// <summary>
    /// Libera un slot y reasigna todos los pedidos de la cola que puedan entrar ahora, en FIFO.
    /// </summary>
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

            // Restaurante elegido se cerró o ya no ofrece el producto
            if (pedido.RestauranteElegidoId.HasValue && elegibles.Count == 0)
            {
                _colaEspera.Remove(nodo);
                _pedidosRegistrados.Remove(pedido.Id);
                string motivo = ResolverMotivoRestauranteNoElegible(
                    pedido.RestauranteElegidoId.Value, restaurantesList,
                    pedido.ProductosEfectivos);
                _pedidosRegistrados.Add(pedido.Id);
                double espera = (DateTime.UtcNow - pedido.HoraIngreso).TotalSeconds;
                resultados.Add(Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0, motivo,
                    0, espera));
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
                resultados.Add(Asignar(pedido, restaurantesList));
            }

            nodo = siguiente;
        }

        return resultados;
    }

    // ── Helpers privados para mensajes de rechazo ─────────────────────────────

    private static string ResolverMotivoSinElegibles(Pedido pedido, List<Restaurante> todos)
    {
        if (!todos.Any())
            return "No hay restaurantes registrados";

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
        if (r == null)
            return $"El restaurante elegido (Id={elegidoId}) no existe";
        if (!r.Disponible)
            return $"El restaurante elegido '{r.Nombre}' está cerrado";
        return $"El restaurante elegido '{r.Nombre}' no ofrece el/los producto(s) del pedido";
    }
}
