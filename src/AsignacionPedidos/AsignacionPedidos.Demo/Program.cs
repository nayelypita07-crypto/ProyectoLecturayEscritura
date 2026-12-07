using AsignacionPedidos;

Console.OutputEncoding = System.Text.Encoding.UTF8;

List<Restaurante> CrearRestaurantes() => new()
{
    new Restaurante { Id = 1, Nombre = "Hamburguesas Express", CapacidadMaxima = 3,
        TiemposPreparacion = new Dictionary<string, int> { ["Hamburguesa"] = 8, ["Papas"] = 5 } },
    new Restaurante { Id = 2, Nombre = "Burger Gourmet", CapacidadMaxima = 2,
        TiemposPreparacion = new Dictionary<string, int> { ["Hamburguesa"] = 12 } },
    new Restaurante { Id = 3, Nombre = "Fast Food Norte", CapacidadMaxima = 3,
        TiemposPreparacion = new Dictionary<string, int> { ["Hamburguesa"] = 10, ["Papas"] = 6 } }
};

var pedidos = new List<Pedido>
{
    new Pedido { Id = 1, Producto = "Hamburguesa" },
    new Pedido { Id = 2, Producto = "Hamburguesa" },
    new Pedido { Id = 3, Producto = "Hamburguesa" },
    new Pedido { Id = 4, Producto = "Papas" },
    new Pedido { Id = 5, Producto = "Hamburguesa", RestauranteElegidoId = 2 }, // el cliente prefiere el Gourmet
    new Pedido { Id = 6, Producto = "Hamburguesa" },
    new Pedido { Id = 7, Producto = "Pizza" } // nadie la ofrece
};

void Ejecutar(string titulo, Func<Pedido, List<Restaurante>, Resultado> asignar)
{
    var restaurantes = CrearRestaurantes();
    var tiempos = new List<double>();
    Console.WriteLine($"=== {titulo} ===");

    foreach (var pedido in pedidos)
    {
        var r = asignar(pedido, restaurantes);
        Console.WriteLine($"Pedido {r.PedidoId}: {r.Estado,-11} {r.RestauranteNombre,-22} {r.TiempoEstimado,6:F1} min  {r.Motivo}");
        if (r.Estado == EstadoPedido.Asignado) tiempos.Add(r.TiempoEstimado);
    }

    double promedio = tiempos.Count > 0 ? tiempos.Average() : 0;
    Console.WriteLine($"Tiempo estimado promedio (pedidos asignados): {promedio:F1} min\n");
}

var heuristica = new AsignadorHeuristico();
var fcfs = new AsignadorFcfs();

Ejecutar("FCFS", (p, rs) => fcfs.Asignar(p, rs));
Ejecutar("Heurística multiobjetivo", (p, rs) => heuristica.Asignar(p, rs));
