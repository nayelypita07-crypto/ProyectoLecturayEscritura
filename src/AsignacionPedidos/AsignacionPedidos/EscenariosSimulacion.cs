using System;
using System.Collections.Generic;
using System.Linq;

namespace AsignacionPedidos;

/// <summary>
/// Catálogo de escenarios controlados y reproducibles (semilla configurable) para la evaluación
/// empírica del Sprint 4: distintos volúmenes, capacidades, tiempos de preparación y
/// preferencias de cliente.
/// </summary>
public static class EscenariosSimulacion
{
    public static List<EscenarioSimulacion> ObtenerTodos() => new()
    {
        CrearEscenario1DemandaBaja(),
        CrearEscenario2HoraPico(),
        CrearEscenario3CuelloDeBotellaAsimetrico(),
        CrearEscenario4PreferenciaMixtaYCombos(),
        CrearEscenario5EstresYEscalabilidad()
    };

    public static List<(int SemillaBase, Func<int, EscenarioSimulacion> Fabrica)> ObtenerFabricasEscenarios() => new()
    {
        (101, CrearEscenario1DemandaBaja),
        (202, CrearEscenario2HoraPico),
        (303, CrearEscenario3CuelloDeBotellaAsimetrico),
        (404, CrearEscenario4PreferenciaMixtaYCombos),
        (505, CrearEscenario5EstresYEscalabilidad)
    };

    public static EscenarioSimulacion? ObtenerPorCodigo(string codigo) =>
        ObtenerTodos().FirstOrDefault(e =>
            string.Equals(e.Codigo, codigo, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// E1 — Operación tranquila: 30 pedidos en ~60 min, 4 restaurantes con capacidad holgada.
    /// Permite verificar comportamiento base sin saturación extrema.
    /// </summary>
    public static EscenarioSimulacion CrearEscenario1DemandaBaja(int semilla = 101)
    {
        var rng = new Random(semilla);

        var restaurantes = new List<Restaurante>
        {
            CrearRest(1, "La Parrilla Express", 4, ("Hamburguesa", 9), ("Papas", 5), ("Pollo", 11)),
            CrearRest(2, "Burger & Grill",      4, ("Hamburguesa", 10), ("Papas", 6), ("Pizza", 15)),
            CrearRest(3, "Sabor Urbano",        5, ("Hamburguesa", 11), ("Papas", 5), ("Pollo", 12)),
            CrearRest(4, "Cocina del Parque",   4, ("Hamburguesa", 10), ("Pizza", 14), ("Pollo", 10))
        };

        var productos = new[] { "Hamburguesa", "Papas", "Pollo", "Pizza" };
        var llegadas = new List<EventoLlegadaPedido>();
        double minuto = 0.0;

        for (int i = 1; i <= 30; i++)
        {
            minuto += 1.2 + rng.NextDouble() * 1.6; // cada 1.2 - 2.8 min
            string prod = productos[rng.Next(productos.Length)];
            double sla = prod == "Pizza" ? 26.0 : 20.0;

            llegadas.Add(new EventoLlegadaPedido
            {
                MinutoLlegada = Math.Round(minuto, 2),
                Pedido = new Pedido
                {
                    Id = i,
                    Producto = prod,
                    TiempoComprometido = sla
                }
            });
        }

        return new EscenarioSimulacion
        {
            Codigo = "E1",
            Nombre = "Demanda Baja / Normal",
            Descripcion = "30 pedidos, 4 restaurantes con capacidad balanceada (4–5). Operación diaria sin saturación.",
            Semilla = semilla,
            Restaurantes = restaurantes,
            Llegadas = llegadas
        };
    }

    /// <summary>
    /// E2 — Hora pico: 120 pedidos con llegadas rápidas sobre 5 restaurantes de capacidades heterogéneas.
    /// Genera congestión real, colas de espera y presión sobre el cumplimiento del SLA.
    /// </summary>
    public static EscenarioSimulacion CrearEscenario2HoraPico(int semilla = 202)
    {
        var rng = new Random(semilla);

        var restaurantes = new List<Restaurante>
        {
            CrearRest(1, "Express Centro",     3, ("Hamburguesa", 8),  ("Papas", 5), ("HotDog", 6)),
            CrearRest(2, "Burger House",       4, ("Hamburguesa", 9),  ("Papas", 6), ("HotDog", 7)),
            CrearRest(3, "Bistro Rápido",      5, ("Hamburguesa", 10), ("Papas", 6), ("HotDog", 7)),
            CrearRest(4, "Parrilla Norte",     5, ("Hamburguesa", 11), ("Papas", 5), ("HotDog", 8)),
            CrearRest(5, "Estación Gourmet",   4, ("Hamburguesa", 10), ("Papas", 6), ("HotDog", 7))
        };

        var productos = new[] { "Hamburguesa", "Hamburguesa", "Papas", "HotDog" };
        var llegadas = new List<EventoLlegadaPedido>();
        double minuto = 0.0;

        for (int i = 1; i <= 120; i++)
        {
            minuto += 0.35 + rng.NextDouble() * 0.55; // alta intensidad: ~1.2 pedidos/min
            string prod = productos[rng.Next(productos.Length)];
            double sla = prod == "Hamburguesa" ? 19.0 : 15.0;

            llegadas.Add(new EventoLlegadaPedido
            {
                MinutoLlegada = Math.Round(minuto, 2),
                Pedido = new Pedido
                {
                    Id = i,
                    Producto = prod,
                    TiempoComprometido = sla
                }
            });
        }

        return new EscenarioSimulacion
        {
            Codigo = "E2",
            Nombre = "Hora Pico / Alta Demanda",
            Descripcion = "120 pedidos con alta frecuencia de llegada sobre 5 restaurantes (capacidades 3–5). Evalúa congestión, colas y SLA.",
            Semilla = semilla,
            Restaurantes = restaurantes,
            Llegadas = llegadas
        };
    }

    /// <summary>
    /// E3 — Capacidades asimétricas y cuello de botella: los restaurantes con menor ID tienen
    /// poca capacidad mientras los de mayor ID tienen mayor capacidad.
    /// Diseñado intencionalmente para exponer el sesgo de FCFS por orden de ID.
    /// </summary>
    public static EscenarioSimulacion CrearEscenario3CuelloDeBotellaAsimetrico(int semilla = 303)
    {
        var rng = new Random(semilla);

        var restaurantes = new List<Restaurante>
        {
            CrearRest(1, "Local Pequeño A",    2, ("Hamburguesa", 9),  ("Papas", 5)),
            CrearRest(2, "Local Pequeño B",    2, ("Hamburguesa", 10), ("Papas", 6)),
            CrearRest(3, "Cocina Amplia C",    6, ("Hamburguesa", 10), ("Papas", 6)),
            CrearRest(4, "Cocina Amplia D",    6, ("Hamburguesa", 11), ("Papas", 6))
        };

        var llegadas = new List<EventoLlegadaPedido>();
        double minuto = 0.0;

        for (int i = 1; i <= 80; i++)
        {
            minuto += 0.65 + rng.NextDouble() * 0.85;
            string prod = rng.NextDouble() < 0.7 ? "Hamburguesa" : "Papas";
            double sla = prod == "Hamburguesa" ? 18.0 : 13.0;

            llegadas.Add(new EventoLlegadaPedido
            {
                MinutoLlegada = Math.Round(minuto, 2),
                Pedido = new Pedido
                {
                    Id = i,
                    Producto = prod,
                    TiempoComprometido = sla
                }
            });
        }

        return new EscenarioSimulacion
        {
            Codigo = "E3",
            Nombre = "Capacidades Asimétricas (Cuello de Botella)",
            Descripcion = "80 pedidos, 4 restaurantes con asimetría de capacidad (2, 2, 6, 6) diseñada para exponer el sesgo por ID de FCFS.",
            Semilla = semilla,
            Restaurantes = restaurantes,
            Llegadas = llegadas
        };
    }

    /// <summary>
    /// E4 — Preferencia mixta del cliente y pedidos multiproducto (combos):
    /// ~35% de los clientes eligen explícitamente su restaurante favorito y ~30% piden combo.
    /// Ambos métodos (Heurística y FCFS) respetan la elección del cliente.
    /// </summary>
    public static EscenarioSimulacion CrearEscenario4PreferenciaMixtaYCombos(int semilla = 404)
    {
        var rng = new Random(semilla);

        var restaurantes = new List<Restaurante>
        {
            CrearRest(1, "Clásico Burger",     3, ("Hamburguesa", 9),  ("Papas", 5), ("Bebida", 2)),
            CrearRest(2, "Artesanal Gourmet",  3, ("Hamburguesa", 12), ("Papas", 6), ("Bebida", 2)),
            CrearRest(3, "Fast Kitchen",       5, ("Hamburguesa", 10), ("Papas", 5), ("Bebida", 2)),
            CrearRest(4, "Zona Food",          4, ("Hamburguesa", 10), ("Papas", 6), ("Bebida", 3)),
            CrearRest(5, "Grill 24/7",         5, ("Hamburguesa", 11), ("Papas", 5), ("Bebida", 2))
        };

        var llegadas = new List<EventoLlegadaPedido>();
        double minuto = 0.0;

        for (int i = 1; i <= 100; i++)
        {
            minuto += 0.55 + rng.NextDouble() * 0.75;
            bool esCombo = rng.NextDouble() < 0.30;
            int? elegido = rng.NextDouble() < 0.35 ? rng.Next(1, 6) : null;

            var pedido = new Pedido
            {
                Id = i,
                RestauranteElegidoId = elegido,
                TiempoComprometido = esCombo ? 28.0 : 20.0
            };

            if (esCombo)
                pedido.Productos = new List<string> { "Hamburguesa", "Papas" };
            else
                pedido.Producto = rng.NextDouble() < 0.75 ? "Hamburguesa" : "Papas";

            llegadas.Add(new EventoLlegadaPedido
            {
                MinutoLlegada = Math.Round(minuto, 2),
                Pedido = pedido
            });
        }

        return new EscenarioSimulacion
        {
            Codigo = "E4",
            Nombre = "Preferencia Mixta y Combos",
            Descripcion = "100 pedidos (35% con restaurante elegido por cliente, 30% combos multiproducto) en 5 restaurantes.",
            Semilla = semilla,
            Restaurantes = restaurantes,
            Llegadas = llegadas
        };
    }

    /// <summary>
    /// E5 — Estrés y escalabilidad (ISO/IEC 25010): 500 pedidos sobre 10 restaurantes
    /// con tiempos y capacidades diversas. Evalúa tiempo de ejecución y comportamiento masivo.
    /// </summary>
    public static EscenarioSimulacion CrearEscenario5EstresYEscalabilidad(int semilla = 505)
    {
        var rng = new Random(semilla);

        var restaurantes = new List<Restaurante>();
        for (int r = 1; r <= 10; r++)
        {
            int cap = r <= 3 ? 3 : (r <= 7 ? 5 : 7);
            int tHamb = 8 + (r % 5);
            int tPapas = 4 + (r % 3);
            int tPollo = 10 + (r % 4);

            var rest = CrearRest(r, $"Restaurante {r:D2}", cap,
                ("Hamburguesa", tHamb), ("Papas", tPapas), ("Pollo", tPollo));

            if (r % 2 == 0)
                rest.AgregarProducto("Pizza", 13 + (r % 4));

            restaurantes.Add(rest);
        }

        var productos = new[] { "Hamburguesa", "Papas", "Pollo", "Pizza" };
        var llegadas = new List<EventoLlegadaPedido>();
        double minuto = 0.0;

        for (int i = 1; i <= 500; i++)
        {
            minuto += 0.15 + rng.NextDouble() * 0.28; // ~4.5 pedidos/min
            string prod = productos[rng.Next(productos.Length)];
            int? elegido = rng.NextDouble() < 0.15 ? rng.Next(1, 11) : null;
            if (elegido.HasValue && prod == "Pizza" && elegido.Value % 2 != 0)
                prod = "Hamburguesa";

            double sla = prod == "Pizza" ? 28.0 : (prod == "Pollo" ? 24.0 : 20.0);

            llegadas.Add(new EventoLlegadaPedido
            {
                MinutoLlegada = Math.Round(minuto, 2),
                Pedido = new Pedido
                {
                    Id = i,
                    Producto = prod,
                    RestauranteElegidoId = elegido,
                    TiempoComprometido = sla
                }
            });
        }

        return new EscenarioSimulacion
        {
            Codigo = "E5",
            Nombre = "Estrés y Escalabilidad (500 pedidos)",
            Descripcion = "500 pedidos en 10 restaurantes con catálogos y capacidades heterogéneas (3–7). Evalúa eficiencia ISO/IEC 25010 y estabilidad.",
            Semilla = semilla,
            Restaurantes = restaurantes,
            Llegadas = llegadas
        };
    }

    /// <summary>
    /// E6 — Saturación Hora Pico (1 000 pedidos): 20 restaurantes con alta frecuencia de llegadas (~7 ped/min).
    /// No se incluye en ObtenerTodos() ni en ObtenerFabricasEscenarios() para mantener los 5 escenarios base.
    /// </summary>
    public static EscenarioSimulacion CrearEscenario6Saturacion1000(int semilla = 606)
    {
        var rng = new Random(semilla);

        var restaurantes = new List<Restaurante>();
        for (int r = 1; r <= 20; r++)
        {
            int cap = r <= 6 ? 3 : (r <= 14 ? 5 : 7);
            int tHamb = 8 + (r % 5);
            int tPapas = 4 + (r % 3);
            int tPollo = 10 + (r % 4);

            var rest = CrearRest(r, $"Restaurante {r:D2}", cap,
                ("Hamburguesa", tHamb), ("Papas", tPapas), ("Pollo", tPollo));

            if (r % 2 == 0)
                rest.AgregarProducto("Pizza", 13 + (r % 4));

            restaurantes.Add(rest);
        }

        var productos = new[] { "Hamburguesa", "Papas", "Pollo", "Pizza" };
        var llegadas = new List<EventoLlegadaPedido>();
        double minuto = 0.0;

        for (int i = 1; i <= 1000; i++)
        {
            minuto += 0.08 + rng.NextDouble() * 0.12; // ~7 pedidos/min
            string prod = productos[rng.Next(productos.Length)];
            int? elegido = rng.NextDouble() < 0.15 ? rng.Next(1, 21) : null;
            if (elegido.HasValue && prod == "Pizza" && elegido.Value % 2 != 0)
                prod = "Hamburguesa";

            double sla = prod == "Pizza" ? 28.0 : (prod == "Pollo" ? 24.0 : 20.0);

            llegadas.Add(new EventoLlegadaPedido
            {
                MinutoLlegada = Math.Round(minuto, 2),
                Pedido = new Pedido
                {
                    Id = i,
                    Producto = prod,
                    RestauranteElegidoId = elegido,
                    TiempoComprometido = sla
                }
            });
        }

        return new EscenarioSimulacion
        {
            Codigo = "E6",
            Nombre = "Saturación Hora Pico (1 000 pedidos)",
            Descripcion = "1 000 pedidos en 20 restaurantes con capacidades heterogéneas (3–7) y alta saturación (~7 pedidos/min).",
            Semilla = semilla,
            Restaurantes = restaurantes,
            Llegadas = llegadas
        };
    }

    public static List<(string NombrePerfil, ConfiguracionHeuristica Config)> PerfilesOperativosM5() => new()
    {
        ("Equilibrado (60/40)",    new ConfiguracionHeuristica { PesoTiempo = 0.60, PesoCarga = 0.40 }),
        ("Hora Pico (20/80)",      new ConfiguracionHeuristica { PesoTiempo = 0.20, PesoCarga = 0.80 }),
        ("Entrega Rápida (85/15)", new ConfiguracionHeuristica { PesoTiempo = 0.85, PesoCarga = 0.15 })
    };

    private static Restaurante CrearRest(int id, string nombre, int capacidad,
        params (string Producto, int Minutos)[] productos)
    {
        var r = new Restaurante
        {
            Id = id,
            Nombre = nombre,
            Disponible = true,
            CapacidadMaxima = capacidad
        };
        foreach (var (prod, min) in productos)
            r.AgregarProducto(prod, min);
        return r;
    }
}
