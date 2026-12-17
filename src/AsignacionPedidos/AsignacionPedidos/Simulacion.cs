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
    public double VariacionTiempoReal { get; init; }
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

    /// <summary>Promedio de tiempo estimado de preparación (min) calculado por M2 para los pedidos asignados.</summary>
    public double TiempoPromedioPreparacionMin { get; init; }

    /// <summary>
    /// Promedio de tiempo real de preparación (min) ejecutado por la cocina.
    /// Coincide con TiempoPromedioPreparacionMin cuando VariacionTiempoReal == 0;
    /// cuando VariacionTiempoReal > 0 incorpora perturbación uniforme en [1 - δ, 1 + δ] (CR-3).
    /// </summary>
    public double TiempoPromedioPreparacionRealMin { get; init; }

    /// <summary>Promedio de tiempo total real (espera en cola + preparación real, min) de los pedidos asignados.</summary>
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
    public int Semilla { get; init; }
    public double VariacionTiempoReal { get; init; }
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

// ── Estructuras estadísticas para evaluación multi-semilla (30 repeticiones) ──

public sealed class ResumenEstadistico
{
    public double Promedio { get; init; }
    public double Min { get; init; }
    public double Max { get; init; }
    public double DesviacionEstandar { get; init; }

    public static ResumenEstadistico Calcular(IReadOnlyList<double> valores)
    {
        if (valores.Count == 0)
            return new ResumenEstadistico();

        double prom = valores.Average();
        double var = valores.Average(v => (v - prom) * (v - prom));
        return new ResumenEstadistico
        {
            Promedio = prom,
            Min = valores.Min(),
            Max = valores.Max(),
            DesviacionEstandar = Math.Sqrt(var)
        };
    }
}

public sealed class ResumenMetodoMultiSemilla
{
    public string NombreMetodo { get; init; } = "";
    public int CantidadSemillas { get; init; }
    public double VariacionTiempoReal { get; init; }

    public ResumenEstadistico PedidosEncolados { get; init; } = new();
    public ResumenEstadistico EsperaEnColaMin { get; init; } = new();
    public ResumenEstadistico PreparacionEstimadaMin { get; init; } = new();
    public ResumenEstadistico PreparacionRealMin { get; init; } = new();
    public ResumenEstadistico TiempoTotalMin { get; init; } = new();
    public ResumenEstadistico PorcentajeDentroSLA { get; init; } = new();
    public ResumenEstadistico DesviacionCargaPct { get; init; } = new();
    public ResumenEstadistico BrechaCargaMaxMinPct { get; init; } = new();
    public ResumenEstadistico CpuPromedioUs { get; init; } = new();
    public ResumenEstadistico CpuTotalMs { get; init; } = new();
    public int TotalViolacionesCapacidad { get; init; }
}

public sealed class ResultadoMultiSemilla
{
    public string CodigoEscenario { get; init; } = "";
    public string NombreEscenario { get; init; } = "";
    public string DescripcionEscenario { get; init; } = "";
    public int CantidadSemillas { get; init; }
    public double VariacionTiempoReal { get; init; }
    public double PesoTiempo { get; init; }
    public double PesoCarga { get; init; }

    public ResumenMetodoMultiSemilla Heuristica { get; init; } = null!;
    public ResumenMetodoMultiSemilla Fcfs { get; init; } = null!;

    public int SemillasHeuristicaMejorSLA { get; init; }
    public int SemillasEmpateSLA { get; init; }
    public int SemillasHeuristicaMejorCarga { get; init; }

    public List<ResultadoComparacion> Corridas { get; init; } = new();

    public double ReduccionEsperaEnColaMin => Fcfs.EsperaEnColaMin.Promedio - Heuristica.EsperaEnColaMin.Promedio;
    public double ReduccionTiempoTotalMin => Fcfs.TiempoTotalMin.Promedio - Heuristica.TiempoTotalMin.Promedio;
    public double MejoraSLAPuntosPct => Heuristica.PorcentajeDentroSLA.Promedio - Fcfs.PorcentajeDentroSLA.Promedio;
    public double ReduccionDesviacionCargaPct =>
        Fcfs.DesviacionCargaPct.Promedio <= 1e-12
            ? 0
            : ((Fcfs.DesviacionCargaPct.Promedio - Heuristica.DesviacionCargaPct.Promedio) / Fcfs.DesviacionCargaPct.Promedio) * 100.0;
}

public sealed class ResultadoSensibilidadMultiSemilla
{
    public string NombrePerfil { get; init; } = "";
    public double PesoTiempo { get; init; }
    public double PesoCarga { get; init; }
    public ResumenMetodoMultiSemilla Resumen { get; init; } = null!;
}

// ── Simulador de eventos discretos ────────────────────────────────────────────

/// <summary>
/// Ejecuta experimentos controlados comparando la Heurística Multiobjetivo contra FCFS
/// sobre copias idénticas de los mismos restaurantes y llegadas de pedidos.
/// Soporta perturbación en el tiempo real de preparación (CR-3) y réplicas multi-semilla.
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
    /// <param name="variacionTiempoReal">
    /// Variación relativa uniforme ±δ sobre el tiempo real de preparación (ej. 0.20 para ±20%).
    /// 0.0 mantiene el tiempo real igual al estimado por M2.
    /// </param>
    public ResultadoComparacion Comparar(
        EscenarioSimulacion escenario,
        ConfiguracionHeuristica? config = null,
        double variacionTiempoReal = 0.0)
    {
        if (escenario == null) throw new ArgumentNullException(nameof(escenario));
        ValidarVariacion(variacionTiempoReal);

        var cfg = ClonarConfiguracion(config ?? new ConfiguracionHeuristica());
        new ModuloEvaluador(cfg, new ModuloEstimador()).ValidarPesos();

        RealizarWarmUp(cfg);

        var metricasHeuristica = EjecutarConHeuristica(
            escenario, cfg, $"Heurística ({cfg.PesoTiempo * 100:F0}/{cfg.PesoCarga * 100:F0})", variacionTiempoReal);
        var metricasFcfs = EjecutarConFcfs(escenario, "FCFS", variacionTiempoReal);

        return new ResultadoComparacion
        {
            CodigoEscenario = escenario.Codigo,
            NombreEscenario = escenario.Nombre,
            DescripcionEscenario = escenario.Descripcion,
            Semilla = escenario.Semilla,
            VariacionTiempoReal = variacionTiempoReal,
            PesoTiempo = cfg.PesoTiempo,
            PesoCarga = cfg.PesoCarga,
            Heuristica = metricasHeuristica,
            Fcfs = metricasFcfs
        };
    }

    /// <summary>
    /// Ejecuta una suite completa de escenarios con una sola semilla por escenario.
    /// </summary>
    public List<ResultadoComparacion> CompararTodos(
        IEnumerable<EscenarioSimulacion> escenarios,
        ConfiguracionHeuristica? config = null,
        double variacionTiempoReal = 0.0)
    {
        if (escenarios == null) throw new ArgumentNullException(nameof(escenarios));
        ValidarVariacion(variacionTiempoReal);
        return escenarios.Select(e => Comparar(e, config, variacionTiempoReal)).ToList();
    }

    /// <summary>
    /// Ejecuta un mismo escenario a lo largo de múltiples semillas independientes (por defecto 30)
    /// con variación en el tiempo real de preparación (por defecto ±20%, CR-3), reportando
    /// promedio, desviación estándar y rango [mín–máx].
    /// </summary>
    public ResultadoMultiSemilla CompararMultiSemilla(
        Func<int, EscenarioSimulacion> fabricaEscenario,
        int cantidadSemillas = 30,
        ConfiguracionHeuristica? config = null,
        double variacionTiempoReal = 0.20,
        int semillaBase = 1000)
    {
        if (fabricaEscenario == null) throw new ArgumentNullException(nameof(fabricaEscenario));
        if (cantidadSemillas <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidadSemillas), "Debe ejecutarse al menos 1 semilla.");
        ValidarVariacion(variacionTiempoReal);

        var cfg = ClonarConfiguracion(config ?? new ConfiguracionHeuristica());
        new ModuloEvaluador(cfg, new ModuloEstimador()).ValidarPesos();
        RealizarWarmUp(cfg);

        var corridas = new List<ResultadoComparacion>(cantidadSemillas);
        for (int i = 0; i < cantidadSemillas; i++)
        {
            var esc = fabricaEscenario(semillaBase + i);
            corridas.Add(Comparar(esc, cfg, variacionTiempoReal));
        }

        var primero = corridas[0];
        string nombreHeur = $"Heurística ({cfg.PesoTiempo * 100:F0}/{cfg.PesoCarga * 100:F0})";

        return new ResultadoMultiSemilla
        {
            CodigoEscenario = primero.CodigoEscenario,
            NombreEscenario = primero.NombreEscenario,
            DescripcionEscenario = primero.DescripcionEscenario,
            CantidadSemillas = cantidadSemillas,
            VariacionTiempoReal = variacionTiempoReal,
            PesoTiempo = cfg.PesoTiempo,
            PesoCarga = cfg.PesoCarga,
            Heuristica = ResumirMetricas(nombreHeur, corridas.Select(c => c.Heuristica).ToList(), variacionTiempoReal),
            Fcfs = ResumirMetricas("FCFS", corridas.Select(c => c.Fcfs).ToList(), variacionTiempoReal),
            SemillasHeuristicaMejorSLA = corridas.Count(c => c.MejoraSLAPuntosPct > 1e-9),
            SemillasEmpateSLA = corridas.Count(c => Math.Abs(c.MejoraSLAPuntosPct) <= 1e-9),
            SemillasHeuristicaMejorCarga = corridas.Count(c => c.Heuristica.DesviacionEstandarCarga < c.Fcfs.DesviacionEstandarCarga),
            Corridas = corridas
        };
    }

    /// <summary>
    /// Ejecuta la suite completa de escenarios en modo multi-semilla (por defecto 30 semillas y ±20%).
    /// </summary>
    public List<ResultadoMultiSemilla> CompararTodosMultiSemilla(
        IEnumerable<(int SemillaBase, Func<int, EscenarioSimulacion> Fabrica)> fabricas,
        int cantidadSemillas = 30,
        ConfiguracionHeuristica? config = null,
        double variacionTiempoReal = 0.20)
    {
        if (fabricas == null) throw new ArgumentNullException(nameof(fabricas));
        return fabricas
            .Select(f => CompararMultiSemilla(f.Fabrica, cantidadSemillas, config, variacionTiempoReal, f.SemillaBase))
            .ToList();
    }

    /// <summary>
    /// Evalúa un mismo escenario con múltiples perfiles de pesos (M5 / REQ-06) sobre 1 semilla.
    /// </summary>
    public List<ResultadoPerfilSensibilidad> EjecutarAnalisisSensibilidad(
        EscenarioSimulacion escenario,
        IEnumerable<(string NombrePerfil, ConfiguracionHeuristica Config)> perfiles,
        double variacionTiempoReal = 0.0)
    {
        if (escenario == null) throw new ArgumentNullException(nameof(escenario));
        if (perfiles == null) throw new ArgumentNullException(nameof(perfiles));
        ValidarVariacion(variacionTiempoReal);

        var resultados = new List<ResultadoPerfilSensibilidad>();
        foreach (var (nombre, config) in perfiles)
        {
            var cfg = ClonarConfiguracion(config);
            new ModuloEvaluador(cfg, new ModuloEstimador()).ValidarPesos();
            RealizarWarmUp(cfg);

            var metricas = EjecutarConHeuristica(escenario, cfg, nombre, variacionTiempoReal);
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

    /// <summary>
    /// Evalúa la sensibilidad de pesos de M5 (REQ-06) sobre múltiples semillas (por defecto 30)
    /// y variación de ±20% en el tiempo real de preparación.
    /// </summary>
    public List<ResultadoSensibilidadMultiSemilla> EjecutarSensibilidadMultiSemilla(
        Func<int, EscenarioSimulacion> fabricaEscenario,
        IEnumerable<(string NombrePerfil, ConfiguracionHeuristica Config)> perfiles,
        int cantidadSemillas = 30,
        double variacionTiempoReal = 0.20,
        int semillaBase = 2000)
    {
        if (fabricaEscenario == null) throw new ArgumentNullException(nameof(fabricaEscenario));
        if (perfiles == null) throw new ArgumentNullException(nameof(perfiles));
        if (cantidadSemillas <= 0)
            throw new ArgumentOutOfRangeException(nameof(cantidadSemillas));
        ValidarVariacion(variacionTiempoReal);

        var escenarios = Enumerable.Range(0, cantidadSemillas)
            .Select(i => fabricaEscenario(semillaBase + i))
            .ToList();

        var resultados = new List<ResultadoSensibilidadMultiSemilla>();
        foreach (var (nombre, config) in perfiles)
        {
            var cfg = ClonarConfiguracion(config);
            new ModuloEvaluador(cfg, new ModuloEstimador()).ValidarPesos();
            RealizarWarmUp(cfg);

            var metricas = escenarios
                .Select(esc => EjecutarConHeuristica(esc, cfg, nombre, variacionTiempoReal))
                .ToList();

            resultados.Add(new ResultadoSensibilidadMultiSemilla
            {
                NombrePerfil = nombre,
                PesoTiempo = cfg.PesoTiempo,
                PesoCarga = cfg.PesoCarga,
                Resumen = ResumirMetricas(nombre, metricas, variacionTiempoReal)
            });
        }
        return resultados;
    }

    /// <summary>Ejecuta únicamente la Heurística Multiobjetivo sobre un escenario.</summary>
    public MetricasMetodo EjecutarConHeuristica(
        EscenarioSimulacion escenario,
        ConfiguracionHeuristica? config = null,
        string? nombreMetodo = null,
        double variacionTiempoReal = 0.0)
    {
        ValidarVariacion(variacionTiempoReal);
        var cfg = ClonarConfiguracion(config ?? new ConfiguracionHeuristica());
        var reloj = new RelojSimulado(0);
        var asignador = new AsignadorHeuristico(cfg, reloj);

        return EjecutarSimulacion(
            escenario,
            nombreMetodo ?? $"Heurística ({cfg.PesoTiempo * 100:F0}/{cfg.PesoCarga * 100:F0})",
            reloj,
            (pedido, rs) => asignador.Asignar(pedido, rs),
            (rId, rs) => asignador.LiberarYReasignar(rId, rs),
            () => asignador.ModuloCapacidad.ColaEspera.Count,
            variacionTiempoReal);
    }

    /// <summary>Ejecuta únicamente FCFS sobre un escenario.</summary>
    public MetricasMetodo EjecutarConFcfs(
        EscenarioSimulacion escenario,
        string nombreMetodo = "FCFS",
        double variacionTiempoReal = 0.0)
    {
        ValidarVariacion(variacionTiempoReal);
        var reloj = new RelojSimulado(0);
        var asignador = new AsignadorFcfs(reloj);

        return EjecutarSimulacion(
            escenario,
            nombreMetodo,
            reloj,
            (pedido, rs) => asignador.Asignar(pedido, rs),
            (rId, rs) => asignador.LiberarYReasignar(rId, rs),
            () => asignador.ColaEspera.Count,
            variacionTiempoReal);
    }

    private MetricasMetodo EjecutarSimulacion(
        EscenarioSimulacion escenario,
        string nombreMetodo,
        RelojSimulado reloj,
        Func<Pedido, List<Restaurante>, Resultado> asignar,
        Func<int, List<Restaurante>, List<Resultado>> liberar,
        Func<int> contarEnCola,
        double variacionTiempoReal)
    {
        var restaurantes = escenario.Restaurantes.Select(ClonarRestaurante).ToList();
        var llegadasOrdenadas = escenario.Llegadas
            .OrderBy(l => l.MinutoLlegada)
            .ThenBy(l => l.Pedido.Id)
            .ToList();

        // Pre-genera factores deterministas por Pedido.Id para garantizar equidad exacta
        // entre Heurística y FCFS cuando hay variación ±δ en el tiempo real de preparación (CR-3).
        var factoresVariacion = GenerarFactoresVariacion(escenario.Semilla, llegadasOrdenadas, variacionTiempoReal);
        var slaPorPedido = llegadasOrdenadas.ToDictionary(l => l.Pedido.Id, l => l.Pedido.TiempoComprometido);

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
        var tiemposRealesPrep = new Dictionary<int, double>();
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
                double factor = factoresVariacion[r.PedidoId];
                double tiempoRealPrep = r.TiempoEstimado * factor;
                tiemposRealesPrep[r.PedidoId] = tiempoRealPrep;

                double minutoFin = minutoActual + tiempoRealPrep;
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

        double prepEstProm = asignados.Count > 0 ? asignados.Average(r => r.TiempoEstimado) : 0.0;
        double prepRealProm = asignados.Count > 0
            ? asignados.Average(r => tiemposRealesPrep[r.PedidoId])
            : 0.0;
        double totalProm = asignados.Count > 0
            ? asignados.Average(r => r.TiempoEsperaEnColaMin + tiemposRealesPrep[r.PedidoId])
            : 0.0;

        int conSlaCount = 0;
        int dentroSlaCount = 0;
        foreach (var r in asignados)
        {
            if (slaPorPedido.TryGetValue(r.PedidoId, out var sla) && sla.HasValue)
            {
                conSlaCount++;
                double totalReal = r.TiempoEsperaEnColaMin + tiemposRealesPrep[r.PedidoId];
                if (totalReal <= sla.Value)
                    dentroSlaCount++;
            }
        }
        double pctSla = conSlaCount > 0 ? (double)dentroSlaCount / conSlaCount * 100.0 : 0.0;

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
            VariacionTiempoReal = variacionTiempoReal,
            TotalPedidos = llegadasOrdenadas.Count,
            PedidosAsignados = asignados.Count,
            PedidosEnEsperaAlFinal = enEsperaFinal,
            PedidosSinOpciones = sinOpciones,
            PedidosQueEsperaronEnCola = pedidosEncolados.Count,
            TiempoPromedioEsperaEnColaMin = esperaProm,
            TiempoPromedioEsperaSoloEncoladosMin = esperaSoloEncolados,
            TiempoMaximoEsperaEnColaMin = esperaMax,
            TiempoPromedioPreparacionMin = prepEstProm,
            TiempoPromedioPreparacionRealMin = prepRealProm,
            TiempoPromedioTotalMin = totalProm,
            PedidosConSLA = conSlaCount,
            PedidosDentroSLA = dentroSlaCount,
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

    // ── Exportación de resultados a CSV ───────────────────────────────────────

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
                m.TiempoPromedioPreparacionRealMin.ToString("F3", inv),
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

    public static string ExportarMultiSemillaCsv(IEnumerable<ResultadoMultiSemilla> resultados)
    {
        var inv = CultureInfo.InvariantCulture;
        var sb = new StringBuilder();
        sb.AppendLine(
            "Escenario,Nombre,Semillas,VariacionPrepPct,Metodo,PesoTiempo,PesoCarga," +
            "EsperaPromMin,EsperaMinMin,EsperaMaxMin," +
            "TotalPromMin,TotalMinMin,TotalMaxMin," +
            "SLAPromPct,SLAMinPct,SLAMaxPct," +
            "DesvCargaPromPct,DesvCargaMinPct,DesvCargaMaxPct," +
            "BrechaPromPct,CpuPromUs,CpuTotalPromMs,ViolacionesCapacidad");

        void AgregarFila(ResultadoMultiSemilla r, ResumenMetodoMultiSemilla m, double? w1, double? w2)
        {
            string w1Str = w1.HasValue ? w1.Value.ToString("F2", inv) : "";
            string w2Str = w2.HasValue ? w2.Value.ToString("F2", inv) : "";
            sb.AppendLine(string.Join(",",
                EscaparCsv(r.CodigoEscenario),
                EscaparCsv(r.NombreEscenario),
                r.CantidadSemillas,
                (r.VariacionTiempoReal * 100).ToString("F0", inv),
                EscaparCsv(m.NombreMetodo),
                w1Str,
                w2Str,
                m.EsperaEnColaMin.Promedio.ToString("F3", inv),
                m.EsperaEnColaMin.Min.ToString("F3", inv),
                m.EsperaEnColaMin.Max.ToString("F3", inv),
                m.TiempoTotalMin.Promedio.ToString("F3", inv),
                m.TiempoTotalMin.Min.ToString("F3", inv),
                m.TiempoTotalMin.Max.ToString("F3", inv),
                m.PorcentajeDentroSLA.Promedio.ToString("F2", inv),
                m.PorcentajeDentroSLA.Min.ToString("F2", inv),
                m.PorcentajeDentroSLA.Max.ToString("F2", inv),
                m.DesviacionCargaPct.Promedio.ToString("F2", inv),
                m.DesviacionCargaPct.Min.ToString("F2", inv),
                m.DesviacionCargaPct.Max.ToString("F2", inv),
                m.BrechaCargaMaxMinPct.Promedio.ToString("F2", inv),
                m.CpuPromedioUs.Promedio.ToString("F2", inv),
                m.CpuTotalMs.Promedio.ToString("F3", inv),
                m.TotalViolacionesCapacidad));
        }

        foreach (var r in resultados)
        {
            AgregarFila(r, r.Fcfs, null, null);
            AgregarFila(r, r.Heuristica, r.PesoTiempo, r.PesoCarga);
        }

        return sb.ToString();
    }

    // ── Helpers privados ──────────────────────────────────────────────────────

    private static ResumenMetodoMultiSemilla ResumirMetricas(
        string nombreMetodo,
        List<MetricasMetodo> corridas,
        double variacionTiempoReal)
    {
        return new ResumenMetodoMultiSemilla
        {
            NombreMetodo = nombreMetodo,
            CantidadSemillas = corridas.Count,
            VariacionTiempoReal = variacionTiempoReal,
            PedidosEncolados = ResumenEstadistico.Calcular(corridas.Select(m => (double)m.PedidosQueEsperaronEnCola).ToList()),
            EsperaEnColaMin = ResumenEstadistico.Calcular(corridas.Select(m => m.TiempoPromedioEsperaEnColaMin).ToList()),
            PreparacionEstimadaMin = ResumenEstadistico.Calcular(corridas.Select(m => m.TiempoPromedioPreparacionMin).ToList()),
            PreparacionRealMin = ResumenEstadistico.Calcular(corridas.Select(m => m.TiempoPromedioPreparacionRealMin).ToList()),
            TiempoTotalMin = ResumenEstadistico.Calcular(corridas.Select(m => m.TiempoPromedioTotalMin).ToList()),
            PorcentajeDentroSLA = ResumenEstadistico.Calcular(corridas.Select(m => m.PorcentajeDentroSLA).ToList()),
            DesviacionCargaPct = ResumenEstadistico.Calcular(corridas.Select(m => m.DesviacionEstandarCarga * 100.0).ToList()),
            BrechaCargaMaxMinPct = ResumenEstadistico.Calcular(corridas.Select(m => m.BrechaCargaMaxMin * 100.0).ToList()),
            CpuPromedioUs = ResumenEstadistico.Calcular(corridas.Select(m => m.TiempoEjecucionPromedioNs / 1000.0).ToList()),
            CpuTotalMs = ResumenEstadistico.Calcular(corridas.Select(m => m.TiempoEjecucionTotalMs).ToList()),
            TotalViolacionesCapacidad = corridas.Sum(m => m.ViolacionesCapacidad)
        };
    }

    private static Dictionary<int, double> GenerarFactoresVariacion(
        int semilla,
        List<EventoLlegadaPedido> llegadas,
        double variacion)
    {
        var factores = new Dictionary<int, double>(llegadas.Count);
        if (variacion <= 0.0)
        {
            foreach (var l in llegadas)
                factores[l.Pedido.Id] = 1.0;
            return factores;
        }

        var rng = new Random(unchecked(semilla * 397 + 17));
        foreach (var l in llegadas.OrderBy(x => x.Pedido.Id))
        {
            double delta = (rng.NextDouble() * 2.0 - 1.0) * variacion; // [-variacion, +variacion]
            factores[l.Pedido.Id] = 1.0 + delta;
        }
        return factores;
    }

    private static void ValidarVariacion(double variacionTiempoReal)
    {
        if (double.IsNaN(variacionTiempoReal) || double.IsInfinity(variacionTiempoReal)
            || variacionTiempoReal < 0.0 || variacionTiempoReal >= 1.0)
        {
            throw new ArgumentOutOfRangeException(nameof(variacionTiempoReal),
                $"La variación del tiempo real debe estar en [0, 1) (valor recibido: {variacionTiempoReal}).");
        }
    }

    private static void RealizarWarmUp(ConfiguracionHeuristica cfg)
    {
        for (int k = 0; k < 5; k++)
        {
            var r = new Restaurante { Id = 1, Nombre = "W", CapacidadMaxima = 1, Disponible = true };
            r.AgregarProducto("Hamburguesa", 10);
            var p1 = new Pedido { Id = 1, Producto = "Hamburguesa", TiempoComprometido = 20 };
            var p2 = new Pedido { Id = 2, Producto = "Hamburguesa", TiempoComprometido = 20 };

            var rsH = new List<Restaurante> { ClonarRestaurante(r) };
            var h = new AsignadorHeuristico(ClonarConfiguracion(cfg), new RelojSimulado(0));
            h.Asignar(p1, rsH);
            h.Asignar(p2, rsH);
            h.LiberarYReasignar(1, rsH);

            var rsF = new List<Restaurante> { ClonarRestaurante(r) };
            var f = new AsignadorFcfs(new RelojSimulado(0));
            f.Asignar(p1, rsF);
            f.Asignar(p2, rsF);
            f.LiberarYReasignar(1, rsF);
        }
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
