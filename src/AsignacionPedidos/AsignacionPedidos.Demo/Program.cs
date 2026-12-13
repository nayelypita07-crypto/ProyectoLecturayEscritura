using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AsignacionPedidos;

Console.OutputEncoding = System.Text.Encoding.UTF8;

// Si se pasa --csv <ruta>, exporta la tabla experimental completa del Sprint 4 y termina
string? rutaCsv = null;
bool soloSimulacion = false;
for (int i = 0; i < args.Length; i++)
{
    if (args[i] == "--csv" && i + 1 < args.Length)
        rutaCsv = args[++i];
    else if (args[i] == "--sprint4")
        soloSimulacion = true;
}

if (!soloSimulacion && rutaCsv == null)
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

// ── Experimentación Controlada Sprint 4 ───────────────────────────────────────
Console.WriteLine("\n====================================================================================");
Console.WriteLine("  SPRINT 4 — EXPERIMENTACIÓN CONTROLADA: HEURÍSTICA MULTIOBJETIVO (60/40) VS FCFS");
Console.WriteLine("====================================================================================");

var simulador   = new SimuladorExperimentos();
var escenarios  = EscenariosSimulacion.ObtenerTodos();
var comparacion = simulador.CompararTodos(escenarios, new ConfiguracionHeuristica { PesoTiempo = 0.60, PesoCarga = 0.40 });

Console.WriteLine(
    $"\n{"Esc",-4} {"Método",-20} {"Asig",5} {"Cola",5} {"Esp(m)",7} {"Prep(m)",8} {"Tot(m)",7} {"SLA%",7} {"DesvC%",7} {"Brecha%",8} {"CPU(µs)",8} {"Tot(ms)",8}");
Console.WriteLine(new string('-', 106));

foreach (var c in comparacion)
{
    void ImprimirFila(string esc, MetricasMetodo m) => Console.WriteLine(
        $"{esc,-4} {m.NombreMetodo,-20} {m.PedidosAsignados,5} {m.PedidosQueEsperaronEnCola,5} " +
        $"{m.TiempoPromedioEsperaEnColaMin,7:F2} {m.TiempoPromedioPreparacionMin,8:F2} " +
        $"{m.TiempoPromedioTotalMin,7:F2} {m.PorcentajeDentroSLA,6:F1}% " +
        $"{m.DesviacionEstandarCarga * 100,6:F1}% {m.BrechaCargaMaxMin * 100,7:F1}% " +
        $"{m.TiempoEjecucionPromedioNs / 1000.0,8:F2} {m.TiempoEjecucionTotalMs,8:F2}");

    ImprimirFila(c.CodigoEscenario, c.Fcfs);
    ImprimirFila("",                c.Heuristica);
    Console.WriteLine(
        $"     Δ Mejora: Espera {(c.ReduccionEsperaEnColaMin >= 0 ? "-" : "+")}{Math.Abs(c.ReduccionEsperaEnColaMin):F2} min | " +
        $"Total {(c.ReduccionTiempoTotalMin >= 0 ? "-" : "+")}{Math.Abs(c.ReduccionTiempoTotalMin):F2} min | " +
        $"SLA {(c.MejoraSLAPuntosPct >= 0 ? "+" : "")}{c.MejoraSLAPuntosPct:F1} pp | " +
        $"Desv.Carga {(c.ReduccionDesviacionCargaPct >= 0 ? "-" : "+")}{Math.Abs(c.ReduccionDesviacionCargaPct):F1}%");
    Console.WriteLine(new string('-', 106));
}

// Detalle de reparto por restaurante en E3 (Cuello de botella asimétrico)
var compE3 = comparacion.First(c => c.CodigoEscenario == "E3");
Console.WriteLine("\n=== Detalle de reparto de carga por restaurante en E3 (Capacidades Asimétricas) ===");
Console.WriteLine($"{"Restaurante",-20} {"Cap",4} | {"FCFS Ped",8} {"FCFS Carga",11} | {"Heur Ped",8} {"Heur Carga",11}");
for (int i = 0; i < compE3.Fcfs.DetalleRestaurantes.Count; i++)
{
    var rf = compE3.Fcfs.DetalleRestaurantes[i];
    var rh = compE3.Heuristica.DetalleRestaurantes[i];
    Console.WriteLine(
        $"{rf.Nombre,-20} {rf.CapacidadMaxima,4} | {rf.PedidosAtendidos,8} {rf.CargaPromedioTemporal * 100,10:F1}% | " +
        $"{rh.PedidosAtendidos,8} {rh.CargaPromedioTemporal * 100,10:F1}%");
}

// Análisis de sensibilidad de pesos M5 en E2 (Hora Pico)
Console.WriteLine("\n=== Análisis de Sensibilidad de Pesos M5 (REQ-06) en E2 (Hora Pico, 120 pedidos) ===");
var sensibilidad = simulador.EjecutarAnalisisSensibilidad(
    EscenariosSimulacion.CrearEscenario2HoraPico(),
    EscenariosSimulacion.PerfilesOperativosM5());

Console.WriteLine($"{"Perfil",-24} {"w1/w2",-11} {"Cola",5} {"Esp(m)",7} {"Prep(m)",8} {"Tot(m)",7} {"SLA%",7} {"DesvC%",7} {"Brecha%",8}");
foreach (var s in sensibilidad)
{
    var m = s.Metricas;
    Console.WriteLine(
        $"{s.NombrePerfil,-24} {s.PesoTiempo:F2}/{s.PesoCarga:F2}   {m.PedidosQueEsperaronEnCola,5} " +
        $"{m.TiempoPromedioEsperaEnColaMin,7:F2} {m.TiempoPromedioPreparacionMin,8:F2} " +
        $"{m.TiempoPromedioTotalMin,7:F2} {m.PorcentajeDentroSLA,6:F1}% " +
        $"{m.DesviacionEstandarCarga * 100,6:F1}% {m.BrechaCargaMaxMin * 100,7:F1}%");
}

if (!string.IsNullOrWhiteSpace(rutaCsv))
{
    string csv = SimuladorExperimentos.ExportarComparacionesCsv(comparacion);
    File.WriteAllText(rutaCsv, csv, System.Text.Encoding.UTF8);
    Console.WriteLine($"\nResultados exportados a: {Path.GetFullPath(rutaCsv)}");
}
