using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace AsignacionPedidos;

// ── Reloj simulado para experimentación controlada (Sprint 4) ─────────────────

/// <summary>
/// Reloj determinista en minutos para ejecutar simulaciones de eventos discretos
/// sin depender del tiempo real del sistema.
/// </summary>
public sealed class RelojSimulado : IReloj
{
    public double AhoraEnMinutos { get; set; }

    public RelojSimulado(double minutoInicial = 0)
    {
        AhoraEnMinutos = minutoInicial;
    }
}

// ── Definición de escenario de simulación ─────────────────────────────────────

public sealed class EventoLlegadaPedido
{
    public double MinutoLlegada { get; init; }
    public Pedido Pedido { get; init; } = null!;
}

public sealed class EscenarioSimulacion
{
    public string Codigo { get; init; } = "";
    public string Nombre { get; init; } = "";
    public string Descripcion { get; init; } = "";
    public int Semilla { get; init; }
    public List<Restaurante> Restaurantes { get; init; } = new();
    public List<EventoLlegadaPedido> Llegadas { get; init; } = new();
}

// ── Métricas por restaurante y globales (§4.1 del entregable metodológico) ────

public sealed class MetricasRestaurante
{
    public int RestauranteId { get; init; }
    public string Nombre { get; init; } = "";
    public int CapacidadMaxima { get; init; }
    public bool Disponible { get; init; }
    public int PedidosAtendidos { get; init; }

    /// <summary>Ocupación promedio ponderada en el tiempo durante el horizonte simulado (0.0 a 1.0).</summary>
    public double CargaPromedioTemporal { get; init; }

    /// <summary>Ocupación máxima alcanzada en algún instante de la simulación (0.0 a 1.0).</summary>
    public double CargaPico { get; init; }

    /// <summary>Porcentaje de los pedidos asignados del escenario atendidos por este restaurante (0 a 100).</summary>
    public double ParticipacionPedidosPct { get; init; }
}

public sealed class MetricasMetodo
{
    public string NombreMetodo { get; init; } = "";
    public int TotalPedidos { get; init; }
    public int PedidosAsignados { get; init; }
    public int PedidosEnEsperaAlFinal { get; init; }
    public int PedidosSinOpciones { get; init; }
    public int PedidosQueEsperaronEnCola { get; init; }

    /// <summary>Promedio de espera en cola (min) sobre todos los pedidos asignados.</summary>
    public double TiempoPromedioEsperaEnColaMin { get; init; }

    /// <summary>Promedio de espera en cola (min) únicamente sobre pedidos que sí entraron a cola.</summary>
    public double TiempoPromedioEsperaSoloEncoladosMin { get; init; }

    /// <summary>Espera máxima registrada en cola (min).</summary>
    public double TiempoMaximoEsperaEnColaMin { get; init; }

    /// <summary>Promedio de tiempo estimado de preparación (min) de los pedidos asignados.</summary>
    public double TiempoPromedioPreparacionMin { get; init; }

    /// <summary>Promedio de tiempo total (espera en cola + preparación, min) de los pedidos asignados.</summary>
    public double TiempoPromedioTotalMin { get; init; }

    public int PedidosConSLA { get; init; }
    public int PedidosDentroSLA { get; init; }

    /// <summary>Porcentaje de pedidos con SLA definido atendidos dentro del tiempo comprometido (0 a 100).</summary>
    public double PorcentajeDentroSLA { get; init; }

    /// <summary>Ocupación promedio temporal entre restaurantes abiertos (0.0 a 1.0).</summary>
    public double CargaPromedioGlobal { get; init; }

    /// <summary>Desviación estándar poblacional de la carga promedio temporal entre restaurantes abiertos (menor = mejor balance).</summary>
    public double DesviacionEstandarCarga { get; init; }

    /// <summary>Diferencia entre la mayor y la menor carga promedio temporal entre restaurantes abiertos (0.0 a 1.0).</summary>
    public double BrechaCargaMaxMin { get; init; }

    /// <summary>Desviación estándar de pedidos atendidos normalizados por capacidad (pedidos / capacidad).</summary>
    public double DesviacionPedidosPorCapacidad { get; init; }

    public int TotalDecisionesMotor { get; init; }
    public double TiempoEjecucionPromedioNs { get; init; }
    public long TiempoEjecucionP95Ns { get; init; }
    public double TiempoEjecucionTotalMs { get; init; }

    /// <summary>Cantidad de veces que un restaurante superó su CapacidadMaxima (siempre debe ser 0, REQ-03).</summary>
    public int ViolacionesCapacidad { get; init; }

    public double HorizonteSimuladoMin { get; init; }
    public List<MetricasRestaurante> DetalleRestaurantes { get; init; } = new();
    public List<Resultado> ResultadosFinales { get; init; } = new();
}

public sealed class ResultadoComparacion
{
    public string CodigoEscenario { get; init; } = "";
    public string NombreEscenario { get; init; } = "";
    public string DescripcionEscenario { get; init; } = "";
    public double PesoTiempo { get; init; }
    public double PesoCarga { get; init; }

    public MetricasMetodo Heuristica { get; init; } = null!;
    public MetricasMetodo Fcfs { get; init; } = null!;

    /// <summary>Reducción de espera promedio en cola (FCFS - Heurística). Positivo = heurística mejora.</summary>
    public double ReduccionEsperaEnColaMin => Fcfs.TiempoPromedioEsperaEnColaMin - Heuristica.TiempoPromedioEsperaEnColaMin;

    /// <summary>Reducción de tiempo total promedio (FCFS - Heurística). Positivo = heurística mejora.</summary>
    public double ReduccionTiempoTotalMin => Fcfs.TiempoPromedioTotalMin - Heuristica.TiempoPromedioTotalMin;

    /// <summary>Ganancia en cumplimiento de SLA en puntos porcentuales (Heurística - FCFS). Positivo = heurística mejora.</summary>
    public double MejoraSLAPuntosPct => Heuristica.PorcentajeDentroSLA - Fcfs.PorcentajeDentroSLA;

    /// <summary>Reducción relativa de la desviación estándar de carga (%). Positivo = mejor equilibrio de la heurística.</summary>
    public double ReduccionDesviacionCargaPct =>
        Fcfs.DesviacionEstandarCarga <= 1e-12
            ? 0
            : ((Fcfs.DesviacionEstandarCarga - Heuristica.DesviacionEstandarCarga) / Fcfs.DesviacionEstandarCarga) * 100.0;
}

public sealed class ResultadoPerfilSensibilidad
{
    public string NombrePerfil { get; init; } = "";
    public double PesoTiempo { get; init; }
    public double PesoCarga { get; init; }
    public MetricasMetodo Metricas { get; init; } = null!;
}

// ── Simulador de eventos discretos ────────────────────────────────────────────

/// <summary>
/// Ejecuta experimentos controlados comparando la Heurística Multiobjetivo contra FCFS
/// sobre copias idénticas de los mismos restaurantes y llegadas de pedidos.
/// </summary>
public sealed class SimuladorExperimentos
{
    private enum TipoEvento
    {
        Liberacion = 0, // Se procesa antes que una llegada en el mismo instante
        Llegada = 1
    }

    private sealed class EventoSimulacion
    {
        public double Minuto { get; init; }
        public TipoEvento Tipo { get; init; }
        public long Secuencia { get; init; }
        public int? RestauranteId { get; init; }
        public Pedido? Pedido { get; init; }
    }

    private static readonly IComparer<(double Minuto, int Prioridad, long Secuencia)> ComparadorEventos =
        Comparer<(double Minuto, int Prioridad, long Secuencia)>.Create((a, b) =>
        {
            int cmp = a.Minuto.CompareTo(b.Minuto);
            if (cmp != 0) return cmp;
            cmp = a.Prioridad.CompareTo(b.Prioridad);
            if (cmp != 0) return cmp;
            return a.Secuencia.CompareTo(b.Secuencia);
        });

    /// <summary>
    /// Compara la Heurística Multiobjetivo (con la configuración indicada) contra FCFS
    /// en exactamente el mismo escenario.
    /// </summary>
    public ResultadoComparacion Comparar(EscenarioSimulacion escenario, ConfiguracionHeuristica? config = null)
    {
        if (escenario == null) throw new ArgumentNullException(nameof(escenario));

        var cfg = ClonarConfiguracion(config ?? new ConfiguracionHeuristica());
        // Validar pesos antes de ejecutar para reportar errores de forma temprana
        new ModuloEvaluador(cfg, new ModuloEstimador()).ValidarPesos();

        // Warm-up breve para reducir ruido del JIT en la primera medición de TiempoEjecucionNs
        RealizarWarmUp(cfg);

        var metricasHeuristica = EjecutarConHeuristica(escenario, cfg,
            $"Heurística ({cfg.PesoTiempo * 100:F0}/{cfg.PesoCarga * 100:F0})");
        var metricasFcfs = EjecutarConFcfs(escenario, "FCFS");

        return new ResultadoComparacion
        {
            CodigoEscenario = escenario.Codigo,
            NombreEscenario = escenario.Nombre,
            DescripcionEscenario = escenario.Descripcion,
            PesoTiempo = cfg.PesoTiempo,
            PesoCarga = cfg.PesoCarga,
            Heuristica = metricasHeuristica,
            Fcfs = metricasFcfs
        };
    }

    /// <summary>
    /// Ejecuta una suite completa de escenarios con la configuración dada.
    /// </summary>
    public List<ResultadoComparacion> CompararTodos(
        IEnumerable<EscenarioSimulacion> escenarios,
        ConfiguracionHeuristica? config = null)
    {
        if (escenarios == null) throw new ArgumentNullException(nameof(escenarios));
        return escenarios.Select(e => Comparar(e, config)).ToList();
    }

    /// <summary>
    /// Evalúa un mismo escenario con múltiples perfiles de pesos (M5 / REQ-06)
    /// para analizar sensibilidad de la heurística.
    /// </summary>
    public List<ResultadoPerfilSensibilidad> EjecutarAnalisisSensibilidad(
        EscenarioSimulacion escenario,
        IEnumerable<(string NombrePerfil, ConfiguracionHeuristica Config)> perfiles)
    {
        if (escenario == null) throw new ArgumentNullException(nameof(escenario));
        if (perfiles == null) throw new ArgumentNullException(nameof(perfiles));

        var resultados = new List<ResultadoPerfilSensibilidad>();
        foreach (var (nombre, config) in perfiles)
        {
            var cfg = ClonarConfiguracion(config);
            new ModuloEvaluador(cfg, new ModuloEstimador()).ValidarPesos();
            RealizarWarmUp(cfg);

            var metricas = EjecutarConHeuristica(escenario, cfg, nombre);
            resultados.Add(new ResultadoPerfilSensibilidad
            {
                NombrePerfil = nombre,
                PesoTiempo = cfg.PesoTiempo,
                PesoCarga = cfg.PesoCarga,
                Metricas = metricas
            });
        }
        return resultados;
    }

    /// <summary>Ejecuta únicamente la Heurística Multiobjetivo sobre un escenario.</summary>
    public MetricasMetodo EjecutarConHeuristica(
        EscenarioSimulacion escenario,
        ConfiguracionHeuristica? config = null,
        string? nombreMetodo = null)
    {
        var cfg = ClonarConfiguracion(config ?? new ConfiguracionHeuristica());
        var reloj = new RelojSimulado(0);
        var asignador = new AsignadorHeuristico(cfg, reloj);

        return EjecutarSimulacion(
            escenario,
            nombreMetodo ?? $"Heurística ({cfg.PesoTiempo * 100:F0}/{cfg.PesoCarga * 100:F0})",
            reloj,
            (pedido, rs) => asignador.Asignar(pedido, rs),
            (rId, rs) => asignador.LiberarYReasignar(rId, rs),
            () => asignador.ModuloCapacidad.ColaEspera.Count);
    }

    /// <summary>Ejecuta únicamente FCFS sobre un escenario.</summary>
    public MetricasMetodo EjecutarConFcfs(EscenarioSimulacion escenario, string nombreMetodo = "FCFS")
    {
        var reloj = new RelojSimulado(0);
        var asignador = new AsignadorFcfs(reloj);

        return EjecutarSimulacion(
            escenario,
            nombreMetodo,
            reloj,
            (pedido, rs) => asignador.Asignar(pedido, rs),
            (rId, rs) => asignador.LiberarYReasignar(rId, rs),
            () => asignador.ColaEspera.Count);
    }

    private MetricasMetodo EjecutarSimulacion(
        EscenarioSimulacion escenario,
        string nombreMetodo,
        RelojSimulado reloj,
        Func<Pedido, List<Restaurante>, Resultado> asignar,
        Func<int, List<Restaurante>, List<Resultado>> liberar,
        Func<int> contarEnCola)
    {
        var restaurantes = escenario.Restaurantes.Select(ClonarRestaurante).ToList();
        var llegadasOrdenadas = escenario.Llegadas
            .OrderBy(l => l.MinutoLlegada)
            .ThenBy(l => l.Pedido.Id)
            .ToList();

        var colaEventos = new PriorityQueue<EventoSimulacion, (double, int, long)>(ComparadorEventos);
        long secuencia = 0;

        foreach (var llegada in llegadasOrdenadas)
        {
            if (llegada.MinutoLlegada < 0)
                throw new ArgumentOutOfRangeException(nameof(escenario),
                    $"El minuto de llegada del pedido {llegada.Pedido.Id} no puede ser negativo.");

            var ev = new EventoSimulacion
            {
                Minuto = llegada.MinutoLlegada,
                Tipo = TipoEvento.Llegada,
                Secuencia = secuencia++,
                Pedido = ClonarPedido(llegada.Pedido)
            };
            colaEventos.Enqueue(ev, (ev.Minuto, (int)ev.Tipo, ev.Secuencia));
        }

        // Acumuladores de carga ponderada en el tiempo por restaurante
        var areaCarga = restaurantes.ToDictionary(r => r.Id, _ => 0.0);
        var cargaPico = restaurantes.ToDictionary(r => r.Id, r => r.Carga);
        var pedidosPorRestaurante = restaurantes.ToDictionary(r => r.Id, _ => 0);

        double tiempoAnterior = 0.0;
        double horizonteFin = 0.0;
        int violacionesCapacidad = 0;

        var resultadosFinales = new Dictionary<int, Resultado>();
        var pedidosEncolados = new HashSet<int>();
        var tiemposDecisionNs = new List<long>();

        void IntegrarCargaHasta(double nuevoTiempo)
        {
            double dt = nuevoTiempo - tiempoAnterior;
            if (dt > 0)
            {
                foreach (var r in restaurantes)
                    areaCarga[r.Id] += r.Carga * dt;
                tiempoAnterior = nuevoTiempo;
            }
            if (nuevoTiempo > horizonteFin)
                horizonteFin = nuevoTiempo;
        }

        void VerificarYRegistrarEstadoRestaurantes()
        {
            foreach (var r in restaurantes)
            {
                if (r.PedidosActivos > r.CapacidadMaxima)
                    violacionesCapacidad++;
                if (r.Carga > cargaPico[r.Id])
                    cargaPico[r.Id] = r.Carga;
            }
        }

        void ProcesarResultado(Resultado r, double minutoActual)
        {
            tiemposDecisionNs.Add(r.TiempoEjecucionNs);

            if (r.Estado == EstadoPedido.EnEspera)
            {
                pedidosEncolados.Add(r.PedidoId);
                resultadosFinales[r.PedidoId] = r;
                return;
            }

            resultadosFinales[r.PedidoId] = r;

            if (r.Estado == EstadoPedido.Asignado && r.RestauranteId.HasValue)
            {
                pedidosPorRestaurante[r.RestauranteId.Value]++;
                double minutoFin = minutoActual + r.TiempoEstimado;
                var evFin = new EventoSimulacion
                {
                    Minuto = minutoFin,
                    Tipo = TipoEvento.Liberacion,
                    Secuencia = secuencia++,
                    RestauranteId = r.RestauranteId.Value
                };
                colaEventos.Enqueue(evFin, (evFin.Minuto, (int)evFin.Tipo, evFin.Secuencia));
            }
        }

        while (colaEventos.Count > 0)
        {
            var ev = colaEventos.Dequeue();
            IntegrarCargaHasta(ev.Minuto);
            reloj.AhoraEnMinutos = ev.Minuto;

            if (ev.Tipo == TipoEvento.Llegada)
            {
                var r = asignar(ev.Pedido!, restaurantes);
                ProcesarResultado(r, ev.Minuto);
            }
            else
            {
                var reasignados = liberar(ev.RestauranteId!.Value, restaurantes);
                foreach (var r in reasignados)
                    ProcesarResultado(r, ev.Minuto);
            }

            VerificarYRegistrarEstadoRestaurantes();
        }

        // ── Cálculo de métricas finales (§4.1) ────────────────────────────────
        var listaFinales = resultadosFinales.Values.OrderBy(r => r.PedidoId).ToList();
        var asignados = listaFinales.Where(r => r.Estado == EstadoPedido.Asignado).ToList();
        var sinOpciones = listaFinales.Count(r => r.Estado == EstadoPedido.SinOpciones);
        var enEsperaFinal = contarEnCola();

        double esperaProm = asignados.Count > 0 ? asignados.Average(r => r.TiempoEsperaEnColaMin) : 0.0;
        var asignadosQueEsperaron = asignados.Where(r => r.TiempoEsperaEnColaMin > 0).ToList();
        double esperaSoloEncolados = asignadosQueEsperaron.Count > 0
            ? asignadosQueEsperaron.Average(r => r.TiempoEsperaEnColaMin)
            : 0.0;
        double esperaMax = asignados.Count > 0 ? asignados.Max(r => r.TiempoEsperaEnColaMin) : 0.0;

        double prepProm = asignados.Count > 0 ? asignados.Average(r => r.TiempoEstimado) : 0.0;
        double totalProm = asignados.Count > 0
            ? asignados.Average(r => r.TiempoEsperaEnColaMin + r.TiempoEstimado)
            : 0.0;

        var conSla = asignados.Where(r => r.DentroDelSLA.HasValue).ToList();
        int dentroSla = conSla.Count(r => r.DentroDelSLA == true);
        double pctSla = conSla.Count > 0 ? (double)dentroSla / conSla.Count * 100.0 : 0.0;

        double horizonteEfectivo = horizonteFin > 0 ? horizonteFin : 1.0;

        var detalleRestaurantes = restaurantes.Select(r => new MetricasRestaurante
        {
            RestauranteId = r.Id,
            Nombre = r.Nombre,
            CapacidadMaxima = r.CapacidadMaxima,
            Disponible = r.Disponible,
            PedidosAtendidos = pedidosPorRestaurante[r.Id],
            CargaPromedioTemporal = areaCarga[r.Id] / horizonteEfectivo,
            CargaPico = cargaPico[r.Id],
            ParticipacionPedidosPct = asignados.Count > 0
                ? (double)pedidosPorRestaurante[r.Id] / asignados.Count * 100.0
                : 0.0
        }).ToList();

        var abiertos = detalleRestaurantes.Where(r => r.Disponible && r.CapacidadMaxima > 0).ToList();
        double cargaPromGlobal = abiertos.Count > 0 ? abiertos.Average(r => r.CargaPromedioTemporal) : 0.0;
        double desvCarga = CalcularDesviacionEstandar(abiertos.Select(r => r.CargaPromedioTemporal).ToList());
        double brechaCarga = abiertos.Count > 0
            ? abiertos.Max(r => r.CargaPromedioTemporal) - abiertos.Min(r => r.CargaPromedioTemporal)
            : 0.0;
        double desvPedidosCap = CalcularDesviacionEstandar(
            abiertos.Select(r => (double)r.PedidosAtendidos / r.CapacidadMaxima).ToList());

        tiemposDecisionNs.Sort();
        double nsProm = tiemposDecisionNs.Count > 0 ? tiemposDecisionNs.Average() : 0.0;
        long nsP95 = tiemposDecisionNs.Count > 0
            ? tiemposDecisionNs[(int)Math.Ceiling(tiemposDecisionNs.Count * 0.95) - 1]
            : 0;
        double totalMs = tiemposDecisionNs.Sum() / 1_000_000.0;

        return new MetricasMetodo
        {
            NombreMetodo = nombreMetodo,
            TotalPedidos = llegadasOrdenadas.Count,
            PedidosAsignados = asignados.Count,
            PedidosEnEsperaAlFinal = enEsperaFinal,
            PedidosSinOpciones = sinOpciones,
            PedidosQueEsperaronEnCola = pedidosEncolados.Count,
            TiempoPromedioEsperaEnColaMin = esperaProm,
            TiempoPromedioEsperaSoloEncoladosMin = esperaSoloEncolados,
            TiempoMaximoEsperaEnColaMin = esperaMax,
            TiempoPromedioPreparacionMin = prepProm,
            TiempoPromedioTotalMin = totalProm,
            PedidosConSLA = conSla.Count,
            PedidosDentroSLA = dentroSla,
            PorcentajeDentroSLA = pctSla,
            CargaPromedioGlobal = cargaPromGlobal,
            DesviacionEstandarCarga = desvCarga,
            BrechaCargaMaxMin = brechaCarga,
            DesviacionPedidosPorCapacidad = desvPedidosCap,
            TotalDecisionesMotor = tiemposDecisionNs.Count,
            TiempoEjecucionPromedioNs = nsProm,
            TiempoEjecucionP95Ns = nsP95,
            TiempoEjecucionTotalMs = totalMs,
            ViolacionesCapacidad = violacionesCapacidad,
            HorizonteSimuladoMin = horizonteFin,
            DetalleRestaurantes = detalleRestaurantes,
            ResultadosFinales = listaFinales
        };
    }

    // ── Exportación de resultados (CSV y Markdown) ────────────────────────────

    public static string ExportarComparacionesCsv(IEnumerable<ResultadoComparacion> comparaciones)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine(
            "Escenario,Nombre,Metodo,PesoTiempo,PesoCarga,TotalPedidos,Asignados,Encolados,SinOpciones," +
            "EsperaPromedioMin,EsperaMaxMin,PreparacionPromedioMin,TiempoTotalPromedioMin," +
            "PedidosDentroSLA,PedidosConSLA,CumplimientoSLAPct," +
            "CargaPromedioPct,DesvEstandarCargaPct,BrechaCargaMaxMinPct," +
            "DecisionesMotor,TiempoEjecucionPromNs,TiempoEjecucionP95Ns,TiempoEjecucionTotalMs,ViolacionesCapacidad");

        void AgregarFila(ResultadoComparacion c, MetricasMetodo m, double? w1, double? w2)
        {
            string w1Str = w1.HasValue ? w1.Value.ToString("F2", inv) : "";
            string w2Str = w2.HasValue ? w2.Value.ToString("F2", inv) : "";
            sb.AppendLine(string.Join(",",
                EscaparCsv(c.CodigoEscenario),
                EscaparCsv(c.NombreEscenario),
                EscaparCsv(m.NombreMetodo),
                w1Str,
                w2Str,
                m.TotalPedidos,
                m.PedidosAsignados,
                m.PedidosQueEsperaronEnCola,
                m.PedidosSinOpciones,
                m.TiempoPromedioEsperaEnColaMin.ToString("F3", inv),
                m.TiempoMaximoEsperaEnColaMin.ToString("F3", inv),
                m.TiempoPromedioPreparacionMin.ToString("F3", inv),
                m.TiempoPromedioTotalMin.ToString("F3", inv),
                m.PedidosDentroSLA,
                m.PedidosConSLA,
                m.PorcentajeDentroSLA.ToString("F2", inv),
                (m.CargaPromedioGlobal * 100).ToString("F2", inv),
                (m.DesviacionEstandarCarga * 100).ToString("F2", inv),
                (m.BrechaCargaMaxMin * 100).ToString("F2", inv),
                m.TotalDecisionesMotor,
                m.TiempoEjecucionPromedioNs.ToString("F0", inv),
                m.TiempoEjecucionP95Ns,
                m.TiempoEjecucionTotalMs.ToString("F3", inv),
                m.ViolacionesCapacidad));
        }

        foreach (var c in comparaciones)
        {
            AgregarFila(c, c.Fcfs, null, null);
            AgregarFila(c, c.Heuristica, c.PesoTiempo, c.PesoCarga);
        }

        return sb.ToString();
    }

    // ── Helpers privados ──────────────────────────────────────────────────────

    private static void RealizarWarmUp(ConfiguracionHeuristica cfg)
    {
        var r = new Restaurante { Id = 1, Nombre = "W", CapacidadMaxima = 2, Disponible = true };
        r.AgregarProducto("Hamburguesa", 10);
        var p = new Pedido { Id = 1, Producto = "Hamburguesa", TiempoComprometido = 20 };

        var h = new AsignadorHeuristico(ClonarConfiguracion(cfg), new RelojSimulado(0));
        h.Asignar(p, new[] { ClonarRestaurante(r) });

        var f = new AsignadorFcfs(new RelojSimulado(0));
        f.Asignar(p, new[] { ClonarRestaurante(r) });
    }

    private static double CalcularDesviacionEstandar(List<double> valores)
    {
        if (valores.Count == 0) return 0.0;
        double media = valores.Average();
        double varianza = valores.Average(v => (v - media) * (v - media));
        return Math.Sqrt(varianza);
    }

    private static string EscaparCsv(string valor)
    {
        if (valor.Contains(',') || valor.Contains('"') || valor.Contains('\n'))
            return $"\"{valor.Replace("\"", "\"\"")}\"";
        return valor;
    }

    public static Restaurante ClonarRestaurante(Restaurante r)
    {
        var copia = new Restaurante
        {
            Id = r.Id,
            Nombre = r.Nombre,
            Disponible = r.Disponible,
            CapacidadMaxima = r.CapacidadMaxima,
            PedidosActivos = r.PedidosActivos
        };
        foreach (var kv in r.TiemposPreparacion)
            copia.AgregarProducto(kv.Key, kv.Value);
        return copia;
    }

    public static Pedido ClonarPedido(Pedido p) => new()
    {
        Id = p.Id,
        Producto = p.Producto,
        Productos = p.Productos != null ? new List<string>(p.Productos) : null,
        TiempoComprometido = p.TiempoComprometido,
        RestauranteElegidoId = p.RestauranteElegidoId
    };

    private static ConfiguracionHeuristica ClonarConfiguracion(ConfiguracionHeuristica cfg) => new()
    {
        PesoTiempo = cfg.PesoTiempo,
        PesoCarga = cfg.PesoCarga
    };
}
