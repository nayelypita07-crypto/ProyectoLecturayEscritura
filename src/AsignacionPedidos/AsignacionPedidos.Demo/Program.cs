using System;
using System.Collections.Generic;
using System.Linq;
using AsignacionPedidos;

Console.OutputEncoding = System.Text.Encoding.UTF8;

// ── Restaurantes de prueba ────────────────────────────────────────────────────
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

// ── Pedidos de prueba ─────────────────────────────────────────────────────────
var pedidos = new List<Pedido>
{
    new() { Id = 1, Producto = "Hamburguesa" },
    new() { Id = 2, Producto = "hamburguesa" },                              // minúscula → mismo resultado
    new() { Id = 3, Producto = "Hamburguesa" },
    new() { Id = 4, Producto = "Papas" },
    new() { Id = 5, Producto = "Hamburguesa", RestauranteElegidoId = 2 },    // cliente prefiere Gourmet
    new() { Id = 6, Producto = "Hamburguesa" },
    new() { Id = 7, Producto = "Pizza" },                                    // nadie la ofrece → SinOpciones
    new() { Id = 8, Productos = new List<string> { "Hamburguesa", "Papas" } }, // lista de productos
    new() { Id = 9, Producto = "Hamburguesa", RestauranteElegidoId = 2,
            TiempoComprometido = 15.0 },                                     // con SLA definido
};

// ── Función auxiliar de ejecución ─────────────────────────────────────────────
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

    // ── Métricas §4.1 ────────────────────────────────────────────────────────
    double promedio = tiempos.Count > 0 ? tiempos.Average() : 0;
    Console.WriteLine($"\n  Tiempo estimado promedio (asignados): {promedio:F1} min");
    if (dentroSla + fueraSla > 0)
        Console.WriteLine($"  Pedidos dentro del SLA: {dentroSla}/{dentroSla + fueraSla}");

    // Reparto de carga por restaurante
    Console.WriteLine("  Carga por restaurante:");
    foreach (var r in restaurantes)
        Console.WriteLine($"    {r.Nombre}: {r.PedidosActivos}/{r.CapacidadMaxima} " +
                          $"({r.Carga * 100:F0}%)");
}

var heuristica = new AsignadorHeuristico();
var fcfs       = new AsignadorFcfs();

Ejecutar("FCFS",                     (p, rs) => fcfs.Asignar(p, rs));
Ejecutar("Heurística multiobjetivo", (p, rs) => heuristica.Asignar(p, rs));

// ── Demo de cola de espera ────────────────────────────────────────────────────
Console.WriteLine("\n=== Demo cola de espera ===");
var rsDemo     = CrearRestaurantes();
var demoAsign  = new AsignadorHeuristico();

// Llenamos Burger Gourmet (cap. 2)
demoAsign.Asignar(new Pedido { Id = 10, Producto = "Hamburguesa", RestauranteElegidoId = 2 }, rsDemo);
demoAsign.Asignar(new Pedido { Id = 11, Producto = "Hamburguesa", RestauranteElegidoId = 2 }, rsDemo);

// Dos pedidos más quedan en cola
var e1 = demoAsign.Asignar(new Pedido { Id = 12, Producto = "Hamburguesa", RestauranteElegidoId = 2 }, rsDemo);
var e2 = demoAsign.Asignar(new Pedido { Id = 13, Producto = "Hamburguesa", RestauranteElegidoId = 2 }, rsDemo);
Console.WriteLine($"Pedido 12: {e1.Estado} → {e1.Motivo}");
Console.WriteLine($"Pedido 13: {e2.Estado} → {e2.Motivo}");
Console.WriteLine($"Pedidos en cola: {demoAsign.ModuloCapacidad.ColaEspera.Count}");

// Liberamos un slot → se procesan todos los de la cola que puedan entrar
var reasignados = demoAsign.LiberarYReasignar(2, rsDemo);
if (reasignados.Count > 0)
    foreach (var r in reasignados)
        Console.WriteLine($"  Reasignado → Pedido {r.PedidoId}: {r.Estado} en " +
                          $"{r.RestauranteNombre} ({r.TiempoEstimado:F1} min) | " +
                          $"Espera: {r.TiempoEsperaEnColaMin:F2} min | CPU: {r.TiempoEjecucionNs} ns");
else
    Console.WriteLine("  Ningún pedido pudo reasignarse aún.");

Console.WriteLine($"Pedidos en cola tras liberar: {demoAsign.ModuloCapacidad.ColaEspera.Count}");
