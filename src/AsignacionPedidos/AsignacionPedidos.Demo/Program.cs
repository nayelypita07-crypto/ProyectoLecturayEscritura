using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AsignacionPedidos;

Console.OutputEncoding = System.Text.Encoding.UTF8;

string? rutaCsvBase = null;
string? rutaCsvMulti = null;
bool soloSimulacion = false;
int semillas = 30;
double variacion = 0.20;

for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--csv" && i + 1 < args.Length)
        rutaCsvBase = args[++i];
    else if (args[i] == "--csv-multi" && i + 1 < args.Length)
        rutaCsvMulti = args[++i];
    else if (args[i] == "--semillas" && i + 1 < args.Length && int.TryParse(args[i + 1], out int s))
    {
        semillas = s;
        i++;
    }
    else if (args[i] == "--sprint4")
        soloSimulacion = true;
}

if (!soloSimulacion && rutaCsvBase == null && rutaCsvMulti == null)
{
    // ── Demo rápida de Sprints 1 y 2 ──────────────────────────────────────────
    List<Restaurante> CrearRestaurantes()
    {
        var r1 = new Restaurante { Id = 1, Nombre = "Hamburguesas Express", CapacidadMaxima = 3 };
        r1.AgregarProducto("Hamburguesa", 8);
        r1.AgregarProducto("Papas", 5);

        var r2 = new Restaurante { Id = 2, Nombre = "Burger Gourmet", CapacidadMaxima = 2 };
        r2.AgregarProducto("Hamburguesa", 12);

        var r3 = new Restaurante { Id = 3, Nombre = "Fast Food Norte", CapacidadMaxima = 3 };
        r3.AgregarProducto("Hamburguesa", 10);
        r3.AgregarProducto("Papas", 6);

        return new() { r1, r2, r3 };
    }

    var pedidos = new List<Pedido>
    {
        new() { Id = 1, Producto = "Hamburguesa" },
        new() { Id = 2, Producto = "hamburguesa" },
        new() { Id = 3, Producto = "Hamburguesa" },
        new() { Id = 4, Producto = "Papas" },
        new() { Id = 5, Producto = "Hamburguesa", RestauranteElegidoId = 2 },
        new() { Id = 6, Producto = "Hamburguesa" },
        new() { Id = 7, Producto = "Pizza" },
        new() { Id = 8, Productos = new List<string> { "Hamburguesa", "Papas" } },
        new() { Id = 9, Producto = "Hamburguesa", RestauranteElegidoId = 2, TiempoComprometido = 15.0 },
    };

    void Ejecutar(string titulo, Func<Pedido, List<Restaurante>, Resultado> asignar)
    {
        var restaurantes = CrearRestaurantes();
        var tiempos      = new List<double>();
        int dentroSla    = 0;
        int fueraSla     = 0;

        Console.WriteLine($"\n=== {titulo} ===");
        foreach (var pedido in pedidos)
        {
            string desc = pedido.Productos is { Count: > 0 }
                ? string.Join("+", pedido.Productos)
                : pedido.Producto;

            var r = asignar(pedido, restaurantes);
            string sla = r.DentroDelSLA.HasValue ? (r.DentroDelSLA.Value ? "✓SLA" : "✗SLA") : "    ";
            Console.WriteLine(
                $"Pedido {r.PedidoId,2} [{desc,-20}]: {r.Estado,-11} {r.RestauranteNombre,-22} " +
                $"{r.TiempoEstimado,6:F1} min  {sla}  {r.Motivo}");

            if (r.Estado == EstadoPedido.Asignado)
            {
                tiempos.Add(r.TiempoEstimado);
                if (r.DentroDelSLA == true)  dentroSla++;
                if (r.DentroDelSLA == false) fueraSla++;
            }
        }

        double promedio = tiempos.Count > 0 ? tiempos.Average() : 0;
        Console.WriteLine($"\n  Tiempo estimado promedio (asignados): {promedio:F1} min");
        if (dentroSla + fueraSla > 0)
            Console.WriteLine($"  Pedidos dentro del SLA: {dentroSla}/{dentroSla + fueraSla}");

        Console.WriteLine("  Carga por restaurante:");
        foreach (var r in restaurantes)
            Console.WriteLine($"    {r.Nombre}: {r.PedidosActivos}/{r.CapacidadMaxima} ({r.Carga * 100:F0}%)");
    }

    var heuristica = new AsignadorHeuristico();
    var fcfs       = new AsignadorFcfs();

    Ejecutar("FCFS (Demo rápida)",                     (p, rs) => fcfs.Asignar(p, rs));
    Ejecutar("Heurística multiobjetivo (Demo rápida)", (p, rs) => heuristica.Asignar(p, rs));
}

// ── 1. Corrida determinista base (1 semilla, 0% variación) ────────────────────
var simulador   = new SimuladorExperimentos();
var cfgDefault  = new ConfiguracionHeuristica { PesoTiempo = 0.60, PesoCarga = 0.40 };
var escenarios  = EscenariosSimulacion.ObtenerTodos();
var comparacion = simulador.CompararTodos(escenarios, cfgDefault, variacionTiempoReal: 0.0);

Console.WriteLine("\n==========================================================================================");
Console.WriteLine("  SPRINT 4 (BASE 1 SEMILLA, 0% VARIACIÓN) — HEURÍSTICA (60/40) VS FCFS");
Console.WriteLine("==========================================================================================");
Console.WriteLine(
    $"\n{"Esc",-4} {"Método",-20} {"Asig",5} {"Cola",5} {"Esp(m)",7} {"Prep(m)",8} {"Tot(m)",7} {"SLA%",7} {"DesvC%",7} {"Brecha%",8} {"CPU(µs)",8} {"Tot(ms)",8}");
Console.WriteLine(new string('-', 106));

foreach (var c in comparacion)
{
    void ImprimirFila(string esc, MetricasMetodo m) => Console.WriteLine(
        $"{esc,-4} {m.NombreMetodo,-20} {m.PedidosAsignados,5} {m.PedidosQueEsperaronEnCola,5} " +
        $"{m.TiempoPromedioEsperaEnColaMin,7:F2} {m.TiempoPromedioPreparacionRealMin,8:F2} " +
        $"{m.TiempoPromedioTotalMin,7:F2} {m.PorcentajeDentroSLA,6:F1}% " +
        $"{m.DesviacionEstandarCarga * 100,6:F1}% {m.BrechaCargaMaxMin * 100,7:F1}% " +
        $"{m.TiempoEjecucionPromedioNs / 1000.0,8:F2} {m.TiempoEjecucionTotalMs,8:F2}");

    ImprimirFila(c.CodigoEscenario, c.Fcfs);
    ImprimirFila("",                c.Heuristica);
    Console.WriteLine(
        $"     Δ: Espera {(c.ReduccionEsperaEnColaMin >= 0 ? "-" : "+")}{Math.Abs(c.ReduccionEsperaEnColaMin):F2} min | " +
        $"Total {(c.ReduccionTiempoTotalMin >= 0 ? "-" : "+")}{Math.Abs(c.ReduccionTiempoTotalMin):F2} min | " +
        $"SLA {(c.MejoraSLAPuntosPct >= 0 ? "+" : "")}{c.MejoraSLAPuntosPct:F1} pp | " +
        $"Desv.Carga {(c.ReduccionDesviacionCargaPct >= 0 ? "-" : "+")}{Math.Abs(c.ReduccionDesviacionCargaPct):F1}%");
    Console.WriteLine(new string('-', 106));
}

// ── 2. Evaluación robusta multi-semilla (30 semillas, ±20% variación CR-3) ───
Console.WriteLine($"\n==========================================================================================");
Console.WriteLine($"  SPRINT 4 (ROBUSTO: {semillas} SEMILLAS, ±{variacion * 100:F0}% VARIACIÓN TIEMPO REAL CR-3)");
Console.WriteLine("==========================================================================================");

var multi = simulador.CompararTodosMultiSemilla(
    EscenariosSimulacion.ObtenerFabricasEscenarios(),
    cantidadSemillas: semillas,
    config: cfgDefault,
    variacionTiempoReal: variacion);

Console.WriteLine(
    $"\n{"Esc",-4} {"Método",-19} {"Espera prom [min–max]",-24} {"Total prom [min–max]",-24} {"SLA% prom [min–max]",-23} {"DesvC% prom [min–max]",-22} {"CPU(ms)",8}");
Console.WriteLine(new string('-', 128));

foreach (var r in multi)
{
    void ImprimirMulti(string esc, ResumenMetodoMultiSemilla m) => Console.WriteLine(
        $"{esc,-4} {m.NombreMetodo,-19} " +
        $"{m.EsperaEnColaMin.Promedio,5:F2} [{m.EsperaEnColaMin.Min:F2}–{m.EsperaEnColaMin.Max:F2}]" +
        $"     {m.TiempoTotalMin.Promedio,5:F2} [{m.TiempoTotalMin.Min:F2}–{m.TiempoTotalMin.Max:F2}]" +
        $"    {m.PorcentajeDentroSLA.Promedio,5:F1}% [{m.PorcentajeDentroSLA.Min:F1}–{m.PorcentajeDentroSLA.Max:F1}]" +
        $"   {m.DesviacionCargaPct.Promedio,4:F1}% [{m.DesviacionCargaPct.Min:F1}–{m.DesviacionCargaPct.Max:F1}]" +
        $"   {m.CpuTotalMs.Promedio,7:F2}");

    ImprimirMulti(r.CodigoEscenario, r.Fcfs);
    ImprimirMulti("",                r.Heuristica);
    Console.WriteLine(
        $"     Δ prom: Espera {(r.ReduccionEsperaEnColaMin >= 0 ? "-" : "+")}{Math.Abs(r.ReduccionEsperaEnColaMin):F2} min | " +
        $"Total {(r.ReduccionTiempoTotalMin >= 0 ? "-" : "+")}{Math.Abs(r.ReduccionTiempoTotalMin):F2} min | " +
        $"SLA {(r.MejoraSLAPuntosPct >= 0 ? "+" : "")}{r.MejoraSLAPuntosPct:F1} pp (gana {r.SemillasHeuristicaMejorSLA}/{r.CantidadSemillas}, empata {r.SemillasEmpateSLA}) | " +
        $"Desv.Carga {(r.ReduccionDesviacionCargaPct >= 0 ? "-" : "+")}{Math.Abs(r.ReduccionDesviacionCargaPct):F1}% (gana {r.SemillasHeuristicaMejorCarga}/{r.CantidadSemillas}) | " +
        $"Viol.Cap: {r.Heuristica.TotalViolacionesCapacidad}");
    Console.WriteLine(new string('-', 128));
}

// ── 3. Análisis de sensibilidad M5 sobre 30 semillas (±20% variación) en E2 ──
Console.WriteLine($"\n=== Sensibilidad de Pesos M5 (REQ-06) en E2 ({semillas} semillas, ±{variacion * 100:F0}% variación) ===");
var sensMulti = simulador.EjecutarSensibilidadMultiSemilla(
    EscenariosSimulacion.CrearEscenario2HoraPico,
    EscenariosSimulacion.PerfilesOperativosM5(),
    cantidadSemillas: semillas,
    variacionTiempoReal: variacion,
    semillaBase: 202);

Console.WriteLine($"{"Perfil",-24} {"w1/w2",-10} {"Espera prom [rango]",-22} {"Total prom [rango]",-22} {"SLA% prom [rango]",-22} {"DesvC% prom [rango]",-20}");
foreach (var s in sensMulti)
{
    var m = s.Resumen;
    Console.WriteLine(
        $"{s.NombrePerfil,-24} {s.PesoTiempo:F2}/{s.PesoCarga:F2} " +
        $"{m.EsperaEnColaMin.Promedio,5:F2} [{m.EsperaEnColaMin.Min:F2}–{m.EsperaEnColaMin.Max:F2}]   " +
        $"{m.TiempoTotalMin.Promedio,5:F2} [{m.TiempoTotalMin.Min:F2}–{m.TiempoTotalMin.Max:F2}]   " +
        $"{m.PorcentajeDentroSLA.Promedio,5:F1}% [{m.PorcentajeDentroSLA.Min:F1}–{m.PorcentajeDentroSLA.Max:F1}]   " +
        $"{m.DesviacionCargaPct.Promedio,4:F1}% [{m.DesviacionCargaPct.Min:F1}–{m.DesviacionCargaPct.Max:F1}]");
}

if (!string.IsNullOrWhiteSpace(rutaCsvBase))
{
    string csv = SimuladorExperimentos.ExportarComparacionesCsv(comparacion);
    File.WriteAllText(rutaCsvBase, csv, System.Text.Encoding.UTF8);
    Console.WriteLine($"\nCSV base (1 semilla) exportado a: {Path.GetFullPath(rutaCsvBase)}");
}

if (!string.IsNullOrWhiteSpace(rutaCsvMulti))
{
    string csvM = SimuladorExperimentos.ExportarMultiSemillaCsv(multi);
    File.WriteAllText(rutaCsvMulti, csvM, System.Text.Encoding.UTF8);
    Console.WriteLine($"CSV multi-semilla ({semillas} semillas, ±{variacion * 100:F0}%) exportado a: {Path.GetFullPath(rutaCsvMulti)}");
}
