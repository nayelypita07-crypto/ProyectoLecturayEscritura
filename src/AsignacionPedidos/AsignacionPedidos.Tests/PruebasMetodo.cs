using System.Collections.Generic;
using AsignacionPedidos;
using Xunit;

public class PruebasMetodo
{
    private static Restaurante Crear(int id, int capacidad, int activos = 0,
        int tiempo = 10, bool disponible = true) => new()
    {
        Id = id,
        Nombre = $"R{id}",
        CapacidadMaxima = capacidad,
        PedidosActivos = activos,
        Disponible = disponible,
        TiemposPreparacion = new Dictionary<string, int> { ["Hamburguesa"] = tiempo }
    };

    private static Pedido Hamburguesa(int id = 1, int? elegido = null) =>
        new() { Id = id, Producto = "Hamburguesa", RestauranteElegidoId = elegido };

    [Fact]
    public void M1_ExcluyeNoDisponiblesYQuienNoOfreceElProducto()
    {
        var r1 = Crear(1, 3);
        var r2 = Crear(2, 3, disponible: false);
        var r3 = Crear(3, 3);
        r3.TiemposPreparacion = new Dictionary<string, int> { ["Pizza"] = 15 };

        var elegibles = new ModuloElegibilidad().ObtenerElegibles(Hamburguesa(), new[] { r1, r2, r3 });

        Assert.Single(elegibles);
        Assert.Equal(1, elegibles[0].Id);
    }

    [Fact]
    public void M2_ElTiempoAumentaConLaCarga()
    {
        var estimador = new ModuloEstimador();
        var vacio = Crear(1, 4, activos: 0, tiempo: 10);
        var mitad = Crear(2, 4, activos: 2, tiempo: 10);

        Assert.Equal(10.0, estimador.EstimarTiempo(vacio, "Hamburguesa"), 3);
        Assert.Equal(15.0, estimador.EstimarTiempo(mitad, "Hamburguesa"), 3);
    }

    [Fact]
    public void M3_PrefiereElRestauranteConMenosCargaSiElTiempoBaseEsIgual()
    {
        var r1 = Crear(1, 4, activos: 3);
        var r2 = Crear(2, 4, activos: 0);

        var opciones = new AsignadorHeuristico().Recomendar(Hamburguesa(), new[] { r1, r2 });

        Assert.Equal(2, opciones[0].Restaurante.Id);
    }

    [Fact]
    public void M4_NoAsignaSiNoHayCapacidadYDejaElPedidoEnEspera()
    {
        var r1 = Crear(1, 2, activos: 2);

        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(), new[] { r1 });

        Assert.Equal(EstadoPedido.EnEspera, resultado.Estado);
        Assert.Equal(2, r1.PedidosActivos);
    }

    [Fact]
    public void M4_RespetaLaEleccionDelCliente()
    {
        var rapido = Crear(1, 3, tiempo: 8);
        var gourmet = Crear(2, 3, tiempo: 12);

        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(elegido: 2), new[] { rapido, gourmet });

        Assert.Equal(EstadoPedido.Asignado, resultado.Estado);
        Assert.Equal(2, resultado.RestauranteId ?? -1);
    }

    [Fact]
    public void Asignar_AumentaLosPedidosActivos()
    {
        var r1 = Crear(1, 3);

        new AsignadorHeuristico().Asignar(Hamburguesa(), new[] { r1 });

        Assert.Equal(1, r1.PedidosActivos);
    }

    [Fact]
    public void SinRestauranteQueOfrezcaElProducto_DevuelveSinOpciones()
    {
        var resultado = new AsignadorHeuristico().Asignar(
            new Pedido { Id = 1, Producto = "Pizza" }, new[] { Crear(1, 3) });

        Assert.Equal(EstadoPedido.SinOpciones, resultado.Estado);
    }

    [Fact]
    public void Fcfs_UsaElPrimerRestauranteConCupoYLaHeuristicaElMenosCargado()
    {
        // R1 ya tiene 2 pedidos de 3; R2 está vacío
        var paraFcfs = new[] { Crear(1, 3, activos: 2), Crear(2, 3) };
        var paraHeuristica = new[] { Crear(1, 3, activos: 2), Crear(2, 3) };

        var fcfs = new AsignadorFcfs().Asignar(Hamburguesa(), paraFcfs);
        var heuristica = new AsignadorHeuristico().Asignar(Hamburguesa(), paraHeuristica);

        Assert.Equal(1, fcfs.RestauranteId ?? -1);
        Assert.Equal(2, heuristica.RestauranteId ?? -1);
    }
}
