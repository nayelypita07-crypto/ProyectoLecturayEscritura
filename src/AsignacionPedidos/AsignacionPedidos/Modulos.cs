using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace AsignacionPedidos;

// M1: filtra los restaurantes que están disponibles y ofrecen todos los productos
//     del pedido (REQ-01). La lista de productos puede tener uno o varios elementos.
public class ModuloElegibilidad
{
    public List<Restaurante> ObtenerElegibles(Pedido pedido, IEnumerable<Restaurante> restaurantes)
    {
        var productos = pedido.ProductosEfectivos;
        return restaurantes
            .Where(r => r.Disponible && productos.All(p => r.OfreceProducto(p)))
            .ToList();
    }
}

// M2: calcula el tiempo estimado de preparación según el/los producto(s)
//     y el factor de carga actual del restaurante (REQ-04).
public class ModuloEstimador
{
    public double EstimarTiempo(Restaurante restaurante, IReadOnlyList<string> productos)
    {
        double tiempoBase = productos.Sum(p => restaurante.TiempoDeProducto(p));
        return tiempoBase * (1 + restaurante.Carga);
    }

    public double EstimarTiempo(Restaurante restaurante, string producto)
        => EstimarTiempo(restaurante, new[] { producto });
}

// M3: calcula el puntaje multiobjetivo (tiempo + carga) y ordena los restaurantes
//     elegibles de mejor a peor opción (REQ-02).
public class ModuloEvaluador
{
    private readonly ConfiguracionHeuristica _config;
    private readonly ModuloEstimador         _estimador;

    private const double ToleranciaSum = 1e-9;

    public ModuloEvaluador(ConfiguracionHeuristica config, ModuloEstimador estimador)
    {
        _config    = config;
        _estimador = estimador;
    }

    /// <summary>
    /// Valida que los pesos estén configurados correctamente.
    /// Se llama desde LiberarYReasignar antes de modificar el estado del sistema.
    /// </summary>
    public void ValidarPesos()
    {
        double suma = _config.SumaPesos;
        if (_config.PesoTiempo == 0 && _config.PesoCarga == 0)
            throw new InvalidOperationException(
                "PesoTiempo y PesoCarga no pueden ser ambos 0: el ranking quedaría solo por Id.");
        if (Math.Abs(suma - 1.0) > ToleranciaSum)
            throw new InvalidOperationException(
                $"La suma de PesoTiempo ({_config.PesoTiempo}) + PesoCarga ({_config.PesoCarga}) " +
                $"debe ser 1.0 (suma actual: {suma:F10}).");
    }

    public List<Opcion> Evaluar(Pedido pedido, List<Restaurante> elegibles)
    {
        if (elegibles.Count == 0) return new List<Opcion>();

        ValidarPesos();

        var productos = pedido.ProductosEfectivos;
        var opciones  = elegibles.Select(r => new Opcion
        {
            Restaurante    = r,
            TiempoEstimado = _estimador.EstimarTiempo(r, productos),
            Carga          = r.Carga
        }).ToList();

        double maxTiempo = opciones.Max(o => o.TiempoEstimado);
        foreach (var o in opciones)
        {
            double tiempoNorm = maxTiempo == 0 ? 0 : o.TiempoEstimado / maxTiempo;
            o.Puntaje = _config.PesoTiempo * tiempoNorm + _config.PesoCarga * o.Carga;
        }

        return opciones.OrderBy(o => o.Puntaje).ThenBy(o => o.Restaurante.Id).ToList();
    }
}

// M4: aplica las reglas de capacidad, respeta la elección del cliente y mantiene
//     la cola de espera con orden FIFO (REQ-03).
public class ModuloCapacidad
{
    private readonly LinkedList<Pedido>      _colaEspera = new();
    private readonly HashSet<int>            _pedidosRegistrados = new();
    private readonly Dictionary<int, double> _horasIngreso = new();

    public IReadOnlyCollection<Pedido> ColaEspera => _colaEspera;

    public Resultado Decidir(Pedido pedido, List<Opcion> opciones,
        IEnumerable<Restaurante>? todosLosRestaurantes = null,
        long tiempoEjecucionNs = 0, double tiempoEsperaEnColaMin = 0)
    {
        if (_pedidosRegistrados.Contains(pedido.Id))
            throw new InvalidOperationException(
                $"El pedido con Id={pedido.Id} ya fue procesado o está en cola.");

        if (opciones.Count == 0)
        {
            string motivo = ResolverMotivoSinOpciones(pedido, todosLosRestaurantes);
            // SinOpciones no queda en _pedidosRegistrados: permite reintentar con el mismo Id.
            // Limpia la hora de ingreso para que un reintento use la hora nueva.
            _horasIngreso.Remove(pedido.Id);
            return Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0, motivo,
                tiempoEjecucionNs, tiempoEsperaEnColaMin);
        }

        Opcion? elegida = null;

        if (pedido.RestauranteElegidoId.HasValue)
        {
            var preferida = opciones.FirstOrDefault(
                o => o.Restaurante.Id == pedido.RestauranteElegidoId.Value);

            if (preferida == null)
            {
                string motivo = ResolverMotivoRestauranteNoEnElegibles(
                    pedido.RestauranteElegidoId.Value, todosLosRestaurantes,
                    pedido.ProductosEfectivos);
                // SinOpciones: no registra ni deja hora de ingreso huérfana.
                _horasIngreso.Remove(pedido.Id);
                return Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0, motivo,
                    tiempoEjecucionNs, tiempoEsperaEnColaMin);
            }

            if (!preferida.Restaurante.TieneCapacidad)
            {
                _colaEspera.AddLast(pedido);
                _pedidosRegistrados.Add(pedido.Id);
                return Resultado.Crear(pedido, EstadoPedido.EnEspera, preferida.Restaurante,
                    preferida.TiempoEstimado,
                    "El restaurante elegido está lleno: pedido en cola de espera",
                    tiempoEjecucionNs, tiempoEsperaEnColaMin);
            }

            elegida = preferida;
        }

        elegida ??= opciones.FirstOrDefault(o => o.Restaurante.TieneCapacidad);

        if (elegida == null)
        {
            _colaEspera.AddLast(pedido);
            _pedidosRegistrados.Add(pedido.Id);
            return Resultado.Crear(pedido, EstadoPedido.EnEspera, null,
                opciones[0].TiempoEstimado,
                "Ningún restaurante tiene capacidad: pedido en cola de espera",
                tiempoEjecucionNs, tiempoEsperaEnColaMin);
        }

        elegida.Restaurante.PedidosActivos++;
        _pedidosRegistrados.Add(pedido.Id);
        return Resultado.Crear(pedido, EstadoPedido.Asignado, elegida.Restaurante,
            elegida.TiempoEstimado, "Asignado",
            tiempoEjecucionNs, tiempoEsperaEnColaMin);
    }

    /// <summary>
    /// Registra la hora de ingreso de un pedido. No modifica el objeto Pedido.
    /// Si el Id ya tiene hora registrada, no la sobreescribe.
    /// </summary>
    public void RegistrarIngreso(int pedidoId, double ahoraEnMinutos)
    {
        _horasIngreso.TryAdd(pedidoId, ahoraEnMinutos);
    }

    /// <summary>
    /// Devuelve la hora de ingreso registrada para el pedido.
    /// Lanza <see cref="InvalidOperationException"/> si el Id no fue registrado
    /// (indica un error de programación: se llama antes de RegistrarIngreso).
    /// </summary>
    public double ObtenerHoraIngreso(int pedidoId)
    {
        if (!_horasIngreso.TryGetValue(pedidoId, out var h))
            throw new InvalidOperationException(
                $"No se encontró hora de ingreso para el pedido Id={pedidoId}. " +
                "Asegúrate de llamar a RegistrarIngreso antes de procesar el pedido.");
        return h;
    }

    /// <summary>
    /// Libera un slot en el restaurante indicado y procesa todos los pedidos de la
    /// cola que puedan asignarse ahora, respetando el orden FIFO.
    /// Los pedidos cuyo restaurante elegido desapareció (cerrado o sin producto) salen
    /// con SinOpciones. Los pedidos sin preferencia que ya no tienen ningún elegible
    /// también salen con SinOpciones en lugar de esperar para siempre.
    /// </summary>
    public List<Resultado> LiberarYReasignar(int restauranteId,
        IEnumerable<Restaurante> restaurantes,
        ModuloElegibilidad m1, ModuloEvaluador m3,
        IReloj reloj)
    {
        var restaurantesList = restaurantes.ToList();
        var restaurante = restaurantesList.FirstOrDefault(r => r.Id == restauranteId);

        if (restaurante == null)
            throw new ArgumentException(
                $"No existe ningún restaurante con Id={restauranteId}.", nameof(restauranteId));

        // Valida pesos ANTES de modificar el estado del sistema
        m3.ValidarPesos();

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
            var elegibles = m1.ObtenerElegibles(pedido, restaurantesList);

            double horaIngreso = ObtenerHoraIngreso(pedido.Id);
            double esperaMin   = reloj.AhoraEnMinutos - horaIngreso;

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
                    ? ResolverMotivoRestauranteNoEnElegibles(
                        pedido.RestauranteElegidoId!.Value, restaurantesList,
                        pedido.ProductosEfectivos)
                    : ResolverMotivoSinOpciones(pedido, restaurantesList);

                resultados.Add(Resultado.Crear(pedido, EstadoPedido.SinOpciones, null, 0, motivo,
                    Utilidades.TicksANs(sw.ElapsedTicks), esperaMin));
                nodo = siguiente;
                continue;
            }

            var opciones = m3.Evaluar(pedido, elegibles);

            bool puedeAsignarse = opciones.Any(o =>
                (!pedido.RestauranteElegidoId.HasValue && o.Restaurante.TieneCapacidad) ||
                (pedido.RestauranteElegidoId.HasValue
                    && o.Restaurante.Id == pedido.RestauranteElegidoId.Value
                    && o.Restaurante.TieneCapacidad));

            if (puedeAsignarse)
            {
                _colaEspera.Remove(nodo);
                _pedidosRegistrados.Remove(pedido.Id);
                _horasIngreso.Remove(pedido.Id);
                // Si Decidir lanza, _pedidosRegistrados ya no tiene el Id y el pedido salió
                // de la cola: el estado no queda a medias y los resultados acumulados son válidos.
                var r = Decidir(pedido, opciones, restaurantesList, 0, esperaMin);
                sw.Stop();
                r.TiempoEjecucionNs = Utilidades.TicksANs(sw.ElapsedTicks);
                resultados.Add(r);
            }
            else
            {
                sw.Stop();
            }

            nodo = siguiente;
        }

        return resultados;
    }

    // ── Helpers privados ──────────────────────────────────────────────────────

    private static string ResolverMotivoSinOpciones(
        Pedido pedido, IEnumerable<Restaurante>? todos)
    {
        if (todos == null)
            return "Ningún restaurante disponible ofrece el/los producto(s)";

        var lista = todos.ToList();
        if (!lista.Any())
            return "No hay restaurantes registrados";

        var productos = pedido.ProductosEfectivos;
        bool algunoCerrado     = lista.Any(r => !r.Disponible);
        bool algunoSinProducto = lista.Any(r => r.Disponible && !productos.All(p => r.OfreceProducto(p)));

        if (algunoCerrado && algunoSinProducto)
            return "No hay restaurantes elegibles: algunos están cerrados y otros no ofrecen el/los producto(s)";
        if (algunoCerrado)
            return "No hay restaurantes elegibles: todos los restaurantes están cerrados";
        return "No hay restaurantes elegibles: ninguno ofrece el/los producto(s) del pedido";
    }

    private static string ResolverMotivoRestauranteNoEnElegibles(
        int elegidoId, IEnumerable<Restaurante>? todos, IReadOnlyList<string> productos)
    {
        if (todos == null)
            return "El restaurante elegido no está disponible o no ofrece el/los producto(s)";

        var r = todos.FirstOrDefault(x => x.Id == elegidoId);
        if (r == null)
            return $"El restaurante elegido (Id={elegidoId}) no existe";
        if (!r.Disponible)
            return $"El restaurante elegido '{r.Nombre}' está cerrado";
        return $"El restaurante elegido '{r.Nombre}' no ofrece el/los producto(s) del pedido";
    }
}
