using System;
using System.Collections.Generic;
using System.Linq;
using AsignacionPedidos;
using Xunit;

public class PruebasMetodo
{
    // ── Helpers ──────────────────────────────────────────────────────────────

    private static Restaurante Crear(int id, int capacidad, int activos = 0,
        int tiempo = 10, bool disponible = true)
    {
        var r = new Restaurante
        {
            Id              = id,
            Nombre          = $"R{id}",
            CapacidadMaxima = capacidad,
            PedidosActivos  = activos,
            Disponible      = disponible,
        };
        r.AgregarProducto("Hamburguesa", tiempo);
        return r;
    }

    private static Pedido Hamburguesa(int id = 1, int? elegido = null) =>
        new() { Id = id, Producto = "Hamburguesa", RestauranteElegidoId = elegido };

    // Wrapper para pruebas que esperan un único resultado de LiberarYReasignar
    private static Resultado? Liberar(AsignadorHeuristico a, int rId, IEnumerable<Restaurante> rs)
        => a.LiberarYReasignar(rId, rs).FirstOrDefault();

    private static Resultado? Liberar(AsignadorFcfs a, int rId, IEnumerable<Restaurante> rs)
        => a.LiberarYReasignar(rId, rs).FirstOrDefault();

    // ── M1 ───────────────────────────────────────────────────────────────────

    [Fact]
    public void M1_ExcluyeNoDisponiblesYQuienNoOfreceElProducto()
    {
        var r1 = Crear(1, 3);
        var r2 = Crear(2, 3, disponible: false);
        var r3 = new Restaurante { Id = 3, Nombre = "R3", CapacidadMaxima = 3 };
        r3.AgregarProducto("Pizza", 15);

        var elegibles = new ModuloElegibilidad().ObtenerElegibles(Hamburguesa(), new[] { r1, r2, r3 });

        Assert.Single(elegibles);
        Assert.Equal(1, elegibles[0].Id);
    }

    [Fact]
    public void M1_InsensibleAMayusculas()
    {
        var r1 = Crear(1, 3);
        var pedido = new Pedido { Id = 1, Producto = "hamburguesa" };

        var elegibles = new ModuloElegibilidad().ObtenerElegibles(pedido, new[] { r1 });

        Assert.Single(elegibles);
    }

    [Fact]
    public void M1_InsensibleAEspacios()
    {
        var r1 = Crear(1, 3);
        var pedido = new Pedido { Id = 1, Producto = " Hamburguesa " };

        var elegibles = new ModuloElegibilidad().ObtenerElegibles(pedido, new[] { r1 });

        Assert.Single(elegibles);
    }

    [Fact]
    public void M1_ExcluyeRestauranteQueSoloOfreceUnoDeLosDosProductos()
    {
        var r1 = Crear(1, 3);
        r1.AgregarProducto("Papas", 5);
        var r2 = Crear(2, 3); // solo Hamburguesa

        var pedido = new Pedido { Id = 1, Productos = new List<string> { "Hamburguesa", "Papas" } };
        var elegibles = new ModuloElegibilidad().ObtenerElegibles(pedido, new[] { r1, r2 });

        Assert.Single(elegibles);
        Assert.Equal(1, elegibles[0].Id);
    }

    // ── M2 ───────────────────────────────────────────────────────────────────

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
    public void M2_SumaTiemposDeVariosProductos()
    {
        var estimador = new ModuloEstimador();
        var r = Crear(1, 4, activos: 0);
        r.AgregarProducto("Papas", 5);

        double tiempo = estimador.EstimarTiempo(r, new[] { "Hamburguesa", "Papas" });

        Assert.Equal(15.0, tiempo, 3);
    }

    [Fact]
    public void M2_LanzaExcepcionSiProductoNoExiste()
    {
        var r = Crear(1, 3);

        Assert.Throws<ArgumentException>(() =>
            new ModuloEstimador().EstimarTiempo(r, "Pizza"));
    }

    // ── M3 ───────────────────────────────────────────────────────────────────

    [Fact]
    public void M3_PrefiereElRestauranteConMenosCargaSiElTiempoBaseEsIgual()
    {
        var r1 = Crear(1, 4, activos: 3);
        var r2 = Crear(2, 4, activos: 0);

        var opciones = new AsignadorHeuristico().Recomendar(Hamburguesa(), new[] { r1, r2 });

        Assert.Equal(2, opciones[0].Restaurante.Id);
    }

    [Fact]
    public void M3_CambioDePesosAlteraElOrden()
    {
        // R1: tiempo base 4, carga 0.5  → con 0.6/0.4 pierde; con 1.0/0.0 gana
        // R2: tiempo base 8, carga 0.0  → con 0.6/0.4 gana; con 1.0/0.0 pierde
        var r1 = new Restaurante { Id = 1, Nombre = "R1", CapacidadMaxima = 4, PedidosActivos = 2 };
        r1.AgregarProducto("Hamburguesa", 4);
        var r2 = new Restaurante { Id = 2, Nombre = "R2", CapacidadMaxima = 4, PedidosActivos = 0 };
        r2.AgregarProducto("Hamburguesa", 8);

        var opcionesDefault    = new AsignadorHeuristico(new ConfiguracionHeuristica())
            .Recomendar(Hamburguesa(), new[] { r1, r2 });
        var opcionesSoloTiempo = new AsignadorHeuristico(
            new ConfiguracionHeuristica { PesoTiempo = 1.0, PesoCarga = 0.0 })
            .Recomendar(Hamburguesa(), new[] { r1, r2 });

        Assert.Equal(2, opcionesDefault[0].Restaurante.Id);
        Assert.Equal(1, opcionesSoloTiempo[0].Restaurante.Id);
    }

    [Fact]
    public void M3_SumaDePesosDistintaDe1_LanzaExcepcion()
    {
        var config = new ConfiguracionHeuristica { PesoTiempo = 0.7, PesoCarga = 0.5 };
        Assert.Throws<InvalidOperationException>(() =>
            new AsignadorHeuristico(config).Recomendar(Hamburguesa(), new[] { Crear(1, 3) }));
    }

    [Fact]
    public void M3_AmbosPesosCero_LanzaExcepcion()
    {
        var config = new ConfiguracionHeuristica { PesoTiempo = 0.0, PesoCarga = 0.0 };
        Assert.Throws<InvalidOperationException>(() =>
            new AsignadorHeuristico(config).Recomendar(Hamburguesa(), new[] { Crear(1, 3) }));
    }

    // ── M4 ───────────────────────────────────────────────────────────────────

    [Fact]
    public void M4_NoAsignaSiNoHayCapacidadYDejaElPedidoEnEspera()
    {
        var r1 = Crear(1, 2, activos: 2);

        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(), new[] { r1 });

        Assert.Equal(EstadoPedido.EnEspera, resultado.Estado);
        Assert.Equal(2, r1.PedidosActivos);
    }

    [Fact]
    public void M4_SinPreferencia_EnEspera_RestauranteIdEsNull()
    {
        var r1 = Crear(1, 1, activos: 1);

        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(), new[] { r1 });

        Assert.Equal(EstadoPedido.EnEspera, resultado.Estado);
        Assert.Null(resultado.RestauranteId);
    }

    [Fact]
    public void M4_RespetaLaEleccionDelCliente()
    {
        var rapido  = Crear(1, 3, tiempo: 8);
        var gourmet = Crear(2, 3, tiempo: 12);

        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(elegido: 2), new[] { rapido, gourmet });

        Assert.Equal(EstadoPedido.Asignado, resultado.Estado);
        Assert.Equal(2, resultado.RestauranteId);
    }

    [Fact]
    public void M4_RestauranteElegidoLleno_DejaEnColaNoRedirige()
    {
        var r1 = Crear(1, 3, tiempo: 8);
        var r2 = Crear(2, 2, activos: 2, tiempo: 12);

        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(elegido: 2), new[] { r1, r2 });

        Assert.Equal(EstadoPedido.EnEspera, resultado.Estado);
        Assert.Equal(2, resultado.RestauranteId); // apunta al elegido, no a R1
    }

    [Fact]
    public void M4_RestauranteElegidoCerrado_MensajeEspecifico()
    {
        var r1 = Crear(1, 3);
        var r2 = Crear(2, 3, disponible: false);

        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(elegido: 2), new[] { r1, r2 });

        Assert.Equal(EstadoPedido.SinOpciones, resultado.Estado);
        Assert.Contains("cerrado", resultado.Motivo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void M4_RestauranteElegidoNoExiste_MensajeEspecifico()
    {
        var r1 = Crear(1, 3);

        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(elegido: 99), new[] { r1 });

        Assert.Equal(EstadoPedido.SinOpciones, resultado.Estado);
        Assert.Contains("no existe", resultado.Motivo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void M4_RestauranteElegidoNoOfreceElProducto_MensajeEspecifico()
    {
        var r1 = Crear(1, 3);
        var r2 = new Restaurante { Id = 2, Nombre = "R2", CapacidadMaxima = 3 };
        r2.AgregarProducto("Pizza", 10);

        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(elegido: 2), new[] { r1, r2 });

        Assert.Equal(EstadoPedido.SinOpciones, resultado.Estado);
        Assert.Contains("no ofrece", resultado.Motivo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void M4_RestauranteElegidoCerradoPeroHayOtroElegible_SinOpcionesNoCambia()
    {
        // R1 disponible con cupo, R2 cerrado y elegido por el cliente.
        // Aunque R1 podría atender, el sistema no redirige: devuelve SinOpciones con motivo claro.
        var r1 = Crear(1, 3);
        var r2 = Crear(2, 3, disponible: false);

        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(elegido: 2), new[] { r1, r2 });

        Assert.Equal(EstadoPedido.SinOpciones, resultado.Estado);
        Assert.Contains("cerrado", resultado.Motivo, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void M4_ColaDeEspera_SeReasignaAlLiberarSlot()
    {
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var asignador = new AsignadorHeuristico();

        var enEspera = asignador.Asignar(Hamburguesa(id: 1), restaurantes);
        Assert.Equal(EstadoPedido.EnEspera, enEspera.Estado);
        Assert.Single(asignador.ModuloCapacidad.ColaEspera);

        var reasignado = Liberar(asignador, 1, restaurantes);

        Assert.NotNull(reasignado);
        Assert.Equal(EstadoPedido.Asignado, reasignado!.Estado);
        Assert.Equal(1, reasignado.RestauranteId);
        Assert.Empty(asignador.ModuloCapacidad.ColaEspera);
    }

    [Fact]
    public void M4_LiberarConColaVacia_DevuelveListaVacia()
    {
        var r1 = Crear(1, 3);
        var asignador = new AsignadorHeuristico();

        var resultados = asignador.LiberarYReasignar(1, new[] { r1 });

        Assert.Empty(resultados);
    }

    [Fact]
    public void M4_LiberarCuandoNingunPedidoPuedeEntrar_DevuelveListaVacia()
    {
        var r1 = Crear(1, 2, activos: 2); // lleno, cap 2
        var r2 = Crear(2, 1, activos: 1); // lleno, cap 1
        var restaurantes = new List<Restaurante> { r1, r2 };
        var asignador = new AsignadorHeuristico();

        asignador.Asignar(Hamburguesa(id: 1, elegido: 2), restaurantes);

        // Liberamos R1 (baja a 1/2), pero el pedido espera R2 que sigue lleno
        var resultados = asignador.LiberarYReasignar(1, restaurantes);

        Assert.Empty(resultados);
        Assert.Single(asignador.ModuloCapacidad.ColaEspera);
    }

    [Fact]
    public void M4_ColaConBloqueoEnCabeza_ReasignaElSiguienteQueEntreEnCupo()
    {
        var r1 = Crear(1, 1, activos: 1);
        var r2 = Crear(2, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1, r2 };
        var asignador = new AsignadorHeuristico();

        asignador.Asignar(Hamburguesa(id: 1, elegido: 1), restaurantes); // en cola, espera R1
        asignador.Asignar(Hamburguesa(id: 2), restaurantes);              // en cola, sin preferencia
        Assert.Equal(2, asignador.ModuloCapacidad.ColaEspera.Count);

        // Liberamos R2: pedido A no puede (R1 sigue lleno); pedido B sí → se asigna B
        var reasignados = asignador.LiberarYReasignar(2, restaurantes);

        Assert.Single(reasignados);
        Assert.Equal(EstadoPedido.Asignado, reasignados[0].Estado);
        Assert.Equal(2, reasignados[0].PedidoId);
        Assert.Single(asignador.ModuloCapacidad.ColaEspera); // A sigue esperando
    }

    [Fact]
    public void M4_OrdenFifo_DosEnColaSeReasignanEnOrden()
    {
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var asignador = new AsignadorHeuristico();

        asignador.Asignar(Hamburguesa(id: 1), restaurantes);
        asignador.Asignar(Hamburguesa(id: 2), restaurantes);
        Assert.Equal(2, asignador.ModuloCapacidad.ColaEspera.Count);

        var primero = Liberar(asignador, 1, restaurantes);
        Assert.Equal(1, primero!.PedidoId);

        var segundo = Liberar(asignador, 1, restaurantes);
        Assert.Equal(2, segundo!.PedidoId);
        Assert.Empty(asignador.ModuloCapacidad.ColaEspera);
    }

    [Fact]
    public void M4_RestauranteEnColaSeCierra_DevuelveSinOpciones()
    {
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var asignador = new AsignadorHeuristico();

        asignador.Asignar(Hamburguesa(id: 1, elegido: 1), restaurantes);
        r1.Disponible = false;

        var resultado = Liberar(asignador, 1, restaurantes);

        Assert.NotNull(resultado);
        Assert.Equal(EstadoPedido.SinOpciones, resultado!.Estado);
        Assert.Contains("cerrado", resultado.Motivo, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(asignador.ModuloCapacidad.ColaEspera);
    }

    [Fact]
    public void M4_LiberarReasignaMultiplesPedidosEnUnSoloPaso()
    {
        // R1 empieza con capacidad 1 llena; se suben a 3 para que ambos pedidos en cola entren
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var asignador = new AsignadorHeuristico();

        asignador.Asignar(Hamburguesa(id: 1), restaurantes);
        asignador.Asignar(Hamburguesa(id: 2), restaurantes);
        Assert.Equal(2, asignador.ModuloCapacidad.ColaEspera.Count);

        // Subimos la capacidad a 3 para que ambos pedidos en cola puedan entrar en una sola liberación
        r1.CapacidadMaxima = 3;
        var resultados = asignador.LiberarYReasignar(1, restaurantes);

        Assert.Equal(2, resultados.Count);
        Assert.All(resultados, r => Assert.Equal(EstadoPedido.Asignado, r.Estado));
        Assert.Empty(asignador.ModuloCapacidad.ColaEspera);
    }

    [Fact]
    public void M4_LiberarYReasignar_IdInexistente_LanzaExcepcion()
    {
        var asignador = new AsignadorHeuristico();

        Assert.Throws<ArgumentException>(() =>
            asignador.LiberarYReasignar(999, new[] { Crear(1, 3) }));
    }

    // ── Métricas Sprint 4 ─────────────────────────────────────────────────────

    // Reloj simulado para pruebas deterministas
    private sealed class RelojFijo : IReloj
    {
        public double AhoraEnMinutos { get; set; }
    }

    [Fact]
    public void Resultado_TiempoEjecucionNs_EsMayorQueZero()
    {
        // >= 0 en lugar de > 0 por resolución del reloj en Windows
        var r1 = Crear(1, 3);
        var heuristica = new AsignadorHeuristico().Asignar(Hamburguesa(id: 1), new[] { r1 });
        var r2 = Crear(1, 3);
        var fcfs = new AsignadorFcfs().Asignar(Hamburguesa(id: 2), new[] { r2 });

        Assert.True(heuristica.TiempoEjecucionNs >= 0,
            $"Heurística: TiempoEjecucionNs={heuristica.TiempoEjecucionNs}");
        Assert.True(fcfs.TiempoEjecucionNs >= 0,
            $"FCFS: TiempoEjecucionNs={fcfs.TiempoEjecucionNs}");
    }

    [Fact]
    public void Resultado_DentroDelSLA_CuandoTiempoComprometidoDefinido()
    {
        // Tiempo estimado = 8 min, espera = 0 → 0 + 8 = 8 ≤ 10 → dentro del SLA
        var r1 = Crear(1, 3, tiempo: 8);
        var pedido = new Pedido { Id = 1, Producto = "Hamburguesa", TiempoComprometido = 10.0 };

        var resultado = new AsignadorHeuristico().Asignar(pedido, new[] { r1 });

        Assert.True(resultado.DentroDelSLA == true);
    }

    [Fact]
    public void Resultado_FueraDelSLA_CuandoTiempoExcede()
    {
        // Tiempo estimado = 15 min > SLA 10 min
        var r1 = Crear(1, 3, tiempo: 15);
        var pedido = new Pedido { Id = 1, Producto = "Hamburguesa", TiempoComprometido = 10.0 };

        var resultado = new AsignadorHeuristico().Asignar(pedido, new[] { r1 });

        Assert.True(resultado.DentroDelSLA == false);
    }

    [Fact]
    public void Resultado_DentroDelSLA_IncluyeEsperaEnCola()
    {
        // SLA = 15 min, espera en cola = 8 min, preparación = 8 min → 16 > 15 → fuera del SLA
        var reloj = new RelojFijo { AhoraEnMinutos = 0 };
        var r1 = Crear(1, 1, activos: 1, tiempo: 8); // lleno al inicio
        var restaurantes = new List<Restaurante> { r1 };
        var asignador = new AsignadorHeuristico(reloj: reloj);

        // Pedido llega a t=0, queda en cola
        var pedido = new Pedido
        {
            Id = 1, Producto = "Hamburguesa",
            TiempoComprometido = 15.0
        };
        asignador.Asignar(pedido, restaurantes);

        // Pasan 8 minutos (simulados) y se libera un slot
        reloj.AhoraEnMinutos = 8.0;
        var reasignados = asignador.LiberarYReasignar(1, restaurantes);

        Assert.Single(reasignados);
        var r = reasignados[0];
        Assert.Equal(EstadoPedido.Asignado, r.Estado);
        Assert.InRange(r.TiempoEsperaEnColaMin, 7.9, 8.1);         // ≈ 8 min de espera
        Assert.True(r.DentroDelSLA == false);                       // 8+8=16 > 15
    }

    [Fact]
    public void M4_RestauranteEnColaSeCierra_OtroElegibleDisponible_DevuelveSinOpciones()
    {
        // R1 lleno (el elegido va a cola), R2 disponible con cupo.
        // R1 se cierra DESPUÉS de que el pedido entró a cola.
        // Al liberar R1, el pedido debe salir con SinOpciones (mensaje "cerrado"),
        // NO quedarse esperando ni asignarse a R2 sin avisar.
        var r1 = Crear(1, 1, activos: 1);
        var r2 = Crear(2, 3); // disponible con cupo
        var restaurantes = new List<Restaurante> { r1, r2 };
        var asignador = new AsignadorHeuristico();

        // Pedido prefiere R1 → va a cola porque está lleno
        asignador.Asignar(Hamburguesa(id: 1, elegido: 1), restaurantes);
        Assert.Single(asignador.ModuloCapacidad.ColaEspera);

        // R1 se cierra
        r1.Disponible = false;

        // Liberar slot de R1: el pedido ya no puede ir a su elegido (cerrado)
        // R2 tiene cupo pero el sistema NO debe redirigir silenciosamente
        var resultados = asignador.LiberarYReasignar(1, restaurantes);

        Assert.Single(resultados);
        Assert.Equal(EstadoPedido.SinOpciones, resultados[0].Estado);
        Assert.Contains("cerrado", resultados[0].Motivo, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(asignador.ModuloCapacidad.ColaEspera);
    }

    [Fact]
    public void Fcfs_RestauranteEnColaSeCierra_OtroElegibleDisponible_DevuelveSinOpciones()
    {
        var r1 = Crear(1, 1, activos: 1);
        var r2 = Crear(2, 3); // disponible con cupo
        var restaurantes = new List<Restaurante> { r1, r2 };
        var fcfs = new AsignadorFcfs();

        fcfs.Asignar(Hamburguesa(id: 1, elegido: 1), restaurantes);
        Assert.Single(fcfs.ColaEspera);

        r1.Disponible = false;

        var resultados = fcfs.LiberarYReasignar(1, restaurantes);

        Assert.Single(resultados);
        Assert.Equal(EstadoPedido.SinOpciones, resultados[0].Estado);
        Assert.Contains("cerrado", resultados[0].Motivo, StringComparison.OrdinalIgnoreCase);
        Assert.Empty(fcfs.ColaEspera);
    }

    [Fact]
    public void Resultado_DentroDelSLA_EsNullSinTiempoComprometido()
    {
        var r1 = Crear(1, 3);
        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(), new[] { r1 });
        Assert.Null(resultado.DentroDelSLA);
    }

    [Fact]
    public void Fcfs_TiempoEsperaEnColaMin_EsPropagadoAlReasignar()
    {
        var reloj = new RelojFijo { AhoraEnMinutos = 0 };
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var fcfs = new AsignadorFcfs(reloj);

        fcfs.Asignar(Hamburguesa(id: 1), restaurantes);

        reloj.AhoraEnMinutos = 5.0;
        var reasignados = fcfs.LiberarYReasignar(1, restaurantes);

        Assert.Single(reasignados);
        Assert.True(reasignados[0].TiempoEsperaEnColaMin >= 4.9,
            $"TiempoEsperaEnColaMin={reasignados[0].TiempoEsperaEnColaMin}");
    }

    // ── Nuevas pruebas: métricas avanzadas ───────────────────────────────────

    [Fact]
    public void Fcfs_SLA_AlReasignar_IncluyeEsperaEnCola()
    {
        // SLA = 15 min, espera = 8 min, preparación = 8 min → 16 > 15 → DentroDelSLA == false
        var reloj = new RelojFijo { AhoraEnMinutos = 0 };
        var r1 = Crear(1, 1, activos: 1, tiempo: 8);
        var restaurantes = new List<Restaurante> { r1 };
        var fcfs = new AsignadorFcfs(reloj);

        var pedido = new Pedido { Id = 1, Producto = "Hamburguesa", TiempoComprometido = 15.0 };
        fcfs.Asignar(pedido, restaurantes);

        reloj.AhoraEnMinutos = 8.0;
        var reasignados = fcfs.LiberarYReasignar(1, restaurantes);

        Assert.Single(reasignados);
        Assert.Equal(EstadoPedido.Asignado, reasignados[0].Estado);
        Assert.InRange(reasignados[0].TiempoEsperaEnColaMin, 7.9, 8.1);
        Assert.True(reasignados[0].DentroDelSLA == false); // 8+8=16 > 15
    }

    [Fact]
    public void DentroDelSLA_EsNull_EnSinOpciones_AunqueTengaTiempoComprometido()
    {
        // SinOpciones → DentroDelSLA debe ser null, no calculado
        var pedido = new Pedido { Id = 1, Producto = "Pizza", TiempoComprometido = 10.0 };
        var resultado = new AsignadorHeuristico().Asignar(pedido, new[] { Crear(1, 3) });

        Assert.Equal(EstadoPedido.SinOpciones, resultado.Estado);
        Assert.Null(resultado.DentroDelSLA);
    }

    [Fact]
    public void DentroDelSLA_EsNull_EnEspera_AunqueTengaTiempoComprometido()
    {
        // EnEspera → DentroDelSLA debe ser null
        var r1 = Crear(1, 1, activos: 1);
        var pedido = new Pedido { Id = 1, Producto = "Hamburguesa", TiempoComprometido = 10.0 };
        var resultado = new AsignadorHeuristico().Asignar(pedido, new[] { r1 });

        Assert.Equal(EstadoPedido.EnEspera, resultado.Estado);
        Assert.Null(resultado.DentroDelSLA);
    }

    [Fact]
    public void MismosPedidos_FcfsYHeuristica_EsperasIndependientesYNoNegativas()
    {
        // Los mismos objetos Pedido pasados primero por FCFS y luego por heurística
        // con relojes distintos deben producir esperas independientes.
        var relojFcfs = new RelojFijo { AhoraEnMinutos = 100 };
        var relojH    = new RelojFijo { AhoraEnMinutos = 200 };

        var r1Fcfs = Crear(1, 1, activos: 1);
        var r1H    = Crear(1, 1, activos: 1);
        var pedido = new Pedido { Id = 1, Producto = "Hamburguesa" };

        var fcfs = new AsignadorFcfs(relojFcfs);
        var heuristica = new AsignadorHeuristico(reloj: relojH);

        fcfs.Asignar(pedido, new[] { r1Fcfs });
        heuristica.Asignar(pedido, new[] { r1H });

        relojFcfs.AhoraEnMinutos = 110; // 10 min después
        relojH.AhoraEnMinutos    = 230; // 30 min después

        var rFcfs = fcfs.LiberarYReasignar(1, new[] { r1Fcfs });
        var rH    = heuristica.LiberarYReasignar(1, new[] { r1H });

        Assert.Single(rFcfs);
        Assert.Single(rH);
        // Esperas distintas (relojFcfs avanzó 10 min, relojH avanzó 30 min)
        Assert.True(rFcfs[0].TiempoEsperaEnColaMin >= 0,
            $"FCFS espera negativa: {rFcfs[0].TiempoEsperaEnColaMin}");
        Assert.True(rH[0].TiempoEsperaEnColaMin >= 0,
            $"Heurística espera negativa: {rH[0].TiempoEsperaEnColaMin}");
        Assert.True(
            Math.Abs(rFcfs[0].TiempoEsperaEnColaMin - rH[0].TiempoEsperaEnColaMin) > 1,
            "Las esperas deberían diferir porque los relojes avanzaron distinto");
    }

    [Fact]
    public void TiempoEjecucionNs_EsPositivo_EnPedidosReasignados_Heuristica()
    {
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var asignador = new AsignadorHeuristico();

        asignador.Asignar(Hamburguesa(id: 1), restaurantes);
        var reasignados = asignador.LiberarYReasignar(1, restaurantes);

        Assert.Single(reasignados);
        Assert.True(reasignados[0].TiempoEjecucionNs >= 0,
            $"TiempoEjecucionNs={reasignados[0].TiempoEjecucionNs}");
    }

    [Fact]
    public void TiempoEjecucionNs_EsPositivo_EnPedidosReasignados_Fcfs()
    {
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var fcfs = new AsignadorFcfs();

        fcfs.Asignar(Hamburguesa(id: 1), restaurantes);
        var reasignados = fcfs.LiberarYReasignar(1, restaurantes);

        Assert.Single(reasignados);
        Assert.True(reasignados[0].TiempoEjecucionNs >= 0,
            $"TiempoEjecucionNs={reasignados[0].TiempoEjecucionNs}");
    }

    [Fact]
    public void LiberarSlot_DosPedidosEnCola_RestaurantesDistintos_AmbosSeasignan()
    {
        // R1 (cap 2) y R2 (cap 2), ambos llenos (2 activos).
        // Pedido A elige R1, pedido B elige R2 → ambos en cola.
        // Ponemos r1 y r2 con 1 activo cada uno (un slot libre) ANTES de llamar a LiberarYReasignar,
        // simulando que se liberó un cupo en cada restaurante externamente.
        // Una sola llamada a LiberarYReasignar(r1) decrementa R1 y procesa TODA la cola:
        // A entra en R1 (ya con cupo), B entra en R2 (también con cupo).
        var r1 = Crear(1, 2, activos: 2);
        var r2 = Crear(2, 2, activos: 2);
        var restaurantes = new List<Restaurante> { r1, r2 };
        var asignador = new AsignadorHeuristico();

        asignador.Asignar(Hamburguesa(id: 1, elegido: 1), restaurantes);
        asignador.Asignar(Hamburguesa(id: 2, elegido: 2), restaurantes);
        Assert.Equal(2, asignador.ModuloCapacidad.ColaEspera.Count);

        // Simulamos que se liberó un cupo en R2 desde fuera (cliente terminó su pedido)
        r2.PedidosActivos = 1;

        // Liberamos R1 (LiberarYReasignar decrementa R1 de 2→1) y recorre toda la cola:
        // A puede entrar en R1 (1 activo de 2), B puede entrar en R2 (1 activo de 2)
        var resultados = asignador.LiberarYReasignar(1, restaurantes);

        Assert.Equal(2, resultados.Count);
        Assert.Equal(EstadoPedido.Asignado, resultados[0].Estado);
        Assert.Equal(1, resultados[0].PedidoId); // A asignado en R1
        Assert.Equal(EstadoPedido.Asignado, resultados[1].Estado);
        Assert.Equal(2, resultados[1].PedidoId); // B asignado en R2
        Assert.Empty(asignador.ModuloCapacidad.ColaEspera);
    }

    [Fact]
    public void PesosInvalidos_LiberarYReasignar_LanzaExcepcionYNoDecrementaPedidosActivos()
    {
        // Arranca con pesos válidos (0.6/0.4) y encola un pedido.
        // Luego cambia los pesos a 0.7/0.5 (suma 1.2) en la misma instancia de configuración.
        // LiberarYReasignar debe lanzar ANTES de decrementar PedidosActivos.
        var config = new ConfiguracionHeuristica(); // 0.6/0.4 → válido
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var asignador = new AsignadorHeuristico(config);

        // Encola el pedido (el restaurante está lleno → EnEspera)
        asignador.Asignar(Hamburguesa(id: 1), restaurantes);
        Assert.Single(asignador.ModuloCapacidad.ColaEspera);

        // Corrompe los pesos en la misma instancia de config
        config.PesoTiempo = 0.7;
        config.PesoCarga  = 0.5; // suma 1.2 → inválido

        int activosAntes = r1.PedidosActivos;

        Assert.Throws<InvalidOperationException>(() =>
            asignador.LiberarYReasignar(1, restaurantes));

        // PedidosActivos NO debe haber disminuido
        Assert.Equal(activosAntes, r1.PedidosActivos);
    }

    [Fact]
    public void Resultado_TiempoEjecucionNs_EsMayorOIgualQueZero()
    {
        var r1 = Crear(1, 3);
        var heuristica = new AsignadorHeuristico().Asignar(Hamburguesa(id: 1), new[] { r1 });
        var r2 = Crear(1, 3);
        var fcfs = new AsignadorFcfs().Asignar(Hamburguesa(id: 2), new[] { r2 });

        Assert.True(heuristica.TiempoEjecucionNs >= 0,
            $"Heurística: TiempoEjecucionNs={heuristica.TiempoEjecucionNs}");
        Assert.True(fcfs.TiempoEjecucionNs >= 0,
            $"FCFS: TiempoEjecucionNs={fcfs.TiempoEjecucionNs}");
    }

    // ── Nuevas pruebas: métricas avanzadas ───────────────────────────────────

    [Fact]
    public void SinPreferencia_EnCola_SaleConSinOpciones_CuandoNoHayElegibles_Heuristica()
    {
        // Pedido sin restaurante elegido entra a cola porque R1 está lleno.
        // R1 se cierra → al liberar, ya no hay ningún elegible → SinOpciones, cola vacía.
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var asignador = new AsignadorHeuristico();

        asignador.Asignar(Hamburguesa(id: 1), restaurantes);
        Assert.Single(asignador.ModuloCapacidad.ColaEspera);

        r1.Disponible = false;
        var resultados = asignador.LiberarYReasignar(1, restaurantes);

        Assert.Single(resultados);
        Assert.Equal(EstadoPedido.SinOpciones, resultados[0].Estado);
        Assert.Empty(asignador.ModuloCapacidad.ColaEspera);
    }

    [Fact]
    public void SinPreferencia_EnCola_SaleConSinOpciones_CuandoNoHayElegibles_Fcfs()
    {
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var fcfs = new AsignadorFcfs();

        fcfs.Asignar(Hamburguesa(id: 1), restaurantes);
        Assert.Single(fcfs.ColaEspera);

        r1.Disponible = false;
        var resultados = fcfs.LiberarYReasignar(1, restaurantes);

        Assert.Single(resultados);
        Assert.Equal(EstadoPedido.SinOpciones, resultados[0].Estado);
        Assert.Empty(fcfs.ColaEspera);
    }

    [Fact]
    public void TrasSinOpciones_MismoPedidoIdPuedeReintentar_Y_EsperaDesdeNuevoIngreso()
    {
        // t=0: intento 1 → SinOpciones (R1 no ofrece Hamburguesa).
        // t=5: intento 2 → R1 ahora ofrece Hamburguesa pero está lleno → EnEspera, entra a cola.
        // t=8: LiberarYReasignar → TiempoEsperaEnColaMin debe ser 3 (desde t=5, no desde t=0).
        var reloj = new RelojFijo { AhoraEnMinutos = 0 };
        var r1 = new Restaurante { Id = 1, Nombre = "R1", CapacidadMaxima = 1, PedidosActivos = 1 };
        r1.AgregarProducto("Pizza", 10); // no ofrece Hamburguesa

        var asignador = new AsignadorHeuristico(reloj: reloj);
        var pedido = new Pedido { Id = 1, Producto = "Hamburguesa" };

        // Intento 1 en t=0 → SinOpciones
        var sinOpciones = asignador.Asignar(pedido, new[] { r1 });
        Assert.Equal(EstadoPedido.SinOpciones, sinOpciones.Estado);

        // R1 agrega Hamburguesa; sigue lleno (1 de 1). Avanzamos a t=5.
        r1.AgregarProducto("Hamburguesa", 8);
        reloj.AhoraEnMinutos = 5.0;

        // Intento 2 en t=5 → EnEspera (hay producto pero no hay cupo)
        var enEspera = asignador.Asignar(pedido, new[] { r1 });
        Assert.Equal(EstadoPedido.EnEspera, enEspera.Estado);
        Assert.Single(asignador.ModuloCapacidad.ColaEspera);

        // Avanzamos a t=8 y liberamos el slot
        reloj.AhoraEnMinutos = 8.0;
        var reasignados = asignador.LiberarYReasignar(1, new[] { r1 });

        Assert.Single(reasignados);
        Assert.Equal(EstadoPedido.Asignado, reasignados[0].Estado);
        // La espera es 8 - 5 = 3 min (desde el segundo intento, no desde t=0)
        Assert.InRange(reasignados[0].TiempoEsperaEnColaMin, 2.9, 3.1);
    }

    [Fact]
    public void TiempoEjecucionNs_EnSinOpciones_EsMayorOIgualQueZero_Heuristica()
    {
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var asignador = new AsignadorHeuristico();

        asignador.Asignar(Hamburguesa(id: 1), restaurantes);

        r1.Disponible = false;
        var resultados = asignador.LiberarYReasignar(1, restaurantes);

        Assert.Single(resultados);
        Assert.Equal(EstadoPedido.SinOpciones, resultados[0].Estado);
        Assert.True(resultados[0].TiempoEjecucionNs >= 0,
            $"TiempoEjecucionNs={resultados[0].TiempoEjecucionNs}");
    }

    [Fact]
    public void TiempoEjecucionNs_EnSinOpciones_EsMayorOIgualQueZero_Fcfs()
    {
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var fcfs = new AsignadorFcfs();

        fcfs.Asignar(Hamburguesa(id: 1), restaurantes);

        r1.Disponible = false;
        var resultados = fcfs.LiberarYReasignar(1, restaurantes);

        Assert.Single(resultados);
        Assert.Equal(EstadoPedido.SinOpciones, resultados[0].Estado);
        Assert.True(resultados[0].TiempoEjecucionNs >= 0,
            $"TiempoEjecucionNs={resultados[0].TiempoEjecucionNs}");
    }

    [Fact]
    public void PedidoSinProducto_NoDejaHoraHuerfana_YReintentoMideDesdeNuevoIngreso()
    {
        // Un pedido con Producto vacío lanza ArgumentException ANTES de registrar la hora.
        // El reintento con el mismo Id corregido debe medir la espera desde el nuevo ingreso.
        var reloj = new RelojFijo { AhoraEnMinutos = 0 };
        var r1 = Crear(1, 1, activos: 1); // lleno → el pedido válido quedará en cola
        var restaurantes = new List<Restaurante> { r1 };
        var asignador = new AsignadorHeuristico(reloj: reloj);

        // Intento con pedido inválido (Producto vacío) en t=0 → debe lanzar sin registrar hora
        var pedidoInvalido = new Pedido { Id = 1, Producto = "" };
        Assert.Throws<ArgumentException>(() => asignador.Asignar(pedidoInvalido, restaurantes));

        // El mismo Id ahora con producto válido en t=10 → debe encolarse (R1 lleno)
        reloj.AhoraEnMinutos = 10.0;
        var pedidoValido = new Pedido { Id = 1, Producto = "Hamburguesa" };
        var enEspera = asignador.Asignar(pedidoValido, restaurantes);
        Assert.Equal(EstadoPedido.EnEspera, enEspera.Estado);

        // Liberar en t=15 → espera = 15 - 10 = 5, no 15 - 0 = 15
        reloj.AhoraEnMinutos = 15.0;
        var reasignados = asignador.LiberarYReasignar(1, restaurantes);

        Assert.Single(reasignados);
        Assert.Equal(EstadoPedido.Asignado, reasignados[0].Estado);
        Assert.InRange(reasignados[0].TiempoEsperaEnColaMin, 4.9, 5.1);
    }

    // ── Pedido duplicado ──────────────────────────────────────────────────────

    [Fact]
    public void Asignar_PedidoDuplicado_LanzaExcepcion()
    {
        var r1 = Crear(1, 3);
        var asignador = new AsignadorHeuristico();

        asignador.Asignar(Hamburguesa(id: 1), new[] { r1 });

        Assert.Throws<InvalidOperationException>(() =>
            asignador.Asignar(Hamburguesa(id: 1), new[] { r1 }));
    }

    [Fact]
    public void Fcfs_PedidoDuplicado_LanzaExcepcion()
    {
        var r1 = Crear(1, 3);
        var fcfs = new AsignadorFcfs();

        fcfs.Asignar(Hamburguesa(id: 1), new[] { r1 });

        Assert.Throws<InvalidOperationException>(() =>
            fcfs.Asignar(Hamburguesa(id: 1), new[] { r1 }));
    }

    // ── Pedido vacío ─────────────────────────────────────────────────────────

    [Fact]
    public void Pedido_SinProducto_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new AsignadorHeuristico().Asignar(
                new Pedido { Id = 1, Producto = "" }, new[] { Crear(1, 3) }));
    }

    [Fact]
    public void Pedido_ListaConElementoBlanco_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new AsignadorHeuristico().Asignar(
                new Pedido { Id = 1, Productos = new List<string> { "Hamburguesa", "" } },
                new[] { Crear(1, 3) }));
    }

    [Fact]
    public void Pedido_ListaConElementoNulo_LanzaArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new AsignadorHeuristico().Asignar(
                new Pedido { Id = 1, Productos = new List<string> { "Hamburguesa", null! } },
                new[] { Crear(1, 3) }));
    }

    // ── Restaurante: valores inválidos ────────────────────────────────────────

    [Fact]
    public void Restaurante_CapacidadNegativa_LanzaExcepcion()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Restaurante { CapacidadMaxima = -1 });
    }

    [Fact]
    public void Restaurante_TiempoCero_LanzaExcepcion()
    {
        var r = new Restaurante { Id = 1, Nombre = "R1", CapacidadMaxima = 3 };
        Assert.Throws<ArgumentOutOfRangeException>(() => r.AgregarProducto("Hamburguesa", 0));
    }

    [Fact]
    public void Restaurante_TiempoNegativo_LanzaExcepcion()
    {
        var r = new Restaurante { Id = 1, Nombre = "R1", CapacidadMaxima = 3 };
        Assert.Throws<ArgumentOutOfRangeException>(() => r.AgregarProducto("Hamburguesa", -5));
    }

    [Fact]
    public void Restaurante_AgregarProductoConEspacios_NormalizaClave()
    {
        var r = new Restaurante { Id = 1, Nombre = "R1", CapacidadMaxima = 3 };
        r.AgregarProducto(" Papas ", 5);

        Assert.True(r.OfreceProducto("Papas"));
        Assert.True(r.OfreceProducto("papas"));
    }

    // ── Generales ────────────────────────────────────────────────────────────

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
    public void Pedido_ListaDeProductos_SeUsaCuandoEstaDisponible()
    {
        var r1 = Crear(1, 3);
        r1.AgregarProducto("Papas", 5);
        var pedido = new Pedido { Id = 1, Productos = new List<string> { "Hamburguesa", "Papas" } };
        var resultado = new AsignadorHeuristico().Asignar(pedido, new[] { r1 });
        Assert.Equal(EstadoPedido.Asignado, resultado.Estado);
    }

    // ── Configuración ────────────────────────────────────────────────────────

    [Fact]
    public void ConfiguracionHeuristica_PesoFueraDeRango_LanzaExcepcion()
    {
        var config = new ConfiguracionHeuristica();
        Assert.Throws<ArgumentOutOfRangeException>(() => config.PesoTiempo = 1.5);
        Assert.Throws<ArgumentOutOfRangeException>(() => config.PesoCarga  = -0.1);
    }

    [Fact]
    public void ConfiguracionHeuristica_NaN_LanzaExcepcion()
    {
        var config = new ConfiguracionHeuristica();
        Assert.Throws<ArgumentOutOfRangeException>(() => config.PesoTiempo = double.NaN);
        Assert.Throws<ArgumentOutOfRangeException>(() => config.PesoCarga  = double.NaN);
    }

    // ── FCFS ─────────────────────────────────────────────────────────────────

    [Fact]
    public void Fcfs_UsaElPrimerRestauranteConCupoYLaHeuristicaElMenosCargado()
    {
        var paraFcfs       = new[] { Crear(1, 3, activos: 2), Crear(2, 3) };
        var paraHeuristica = new[] { Crear(1, 3, activos: 2), Crear(2, 3) };

        var fcfs       = new AsignadorFcfs().Asignar(Hamburguesa(), paraFcfs);
        var heuristica = new AsignadorHeuristico().Asignar(Hamburguesa(), paraHeuristica);

        Assert.Equal(1, fcfs.RestauranteId);
        Assert.Equal(2, heuristica.RestauranteId);
    }

    [Fact]
    public void Fcfs_RespetaRestauranteElegidoYDevuelveTiempoReal()
    {
        var r1 = Crear(1, 3, tiempo: 8);
        var r2 = Crear(2, 3, tiempo: 12);

        var resultado = new AsignadorFcfs().Asignar(Hamburguesa(elegido: 2), new[] { r1, r2 });

        Assert.Equal(EstadoPedido.Asignado, resultado.Estado);
        Assert.Equal(2, resultado.RestauranteId);
        Assert.True(resultado.TiempoEstimado > 0);
    }

    [Fact]
    public void Fcfs_SinCupo_RestauranteIdNullYTiempoEstimadoNoZero()
    {
        var r1 = Crear(1, 2, activos: 2, tiempo: 10);
        var resultado = new AsignadorFcfs().Asignar(Hamburguesa(), new[] { r1 });

        Assert.Equal(EstadoPedido.EnEspera, resultado.Estado);
        Assert.Null(resultado.RestauranteId);
        Assert.True(resultado.TiempoEstimado > 0);
    }

    [Fact]
    public void Fcfs_TieneCola_YLiberaYReasignaComoLaHeuristica()
    {
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var fcfs = new AsignadorFcfs();

        fcfs.Asignar(Hamburguesa(id: 1), restaurantes);
        Assert.Single(fcfs.ColaEspera);

        var reasignado = Liberar(fcfs, 1, restaurantes);

        Assert.NotNull(reasignado);
        Assert.Equal(EstadoPedido.Asignado, reasignado!.Estado);
        Assert.Empty(fcfs.ColaEspera);
    }

    [Fact]
    public void Fcfs_ColaVacia_LiberarDevuelveListaVacia()
    {
        var r1 = Crear(1, 3);
        Assert.Empty(new AsignadorFcfs().LiberarYReasignar(1, new[] { r1 }));
    }

    [Fact]
    public void Fcfs_BloqueoEnCabeza_ReasignaElSiguienteQueEntreEnCupo()
    {
        var r1 = Crear(1, 1, activos: 1);
        var r2 = Crear(2, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1, r2 };
        var fcfs = new AsignadorFcfs();

        fcfs.Asignar(Hamburguesa(id: 1, elegido: 1), restaurantes);
        fcfs.Asignar(Hamburguesa(id: 2), restaurantes);

        var reasignado = Liberar(fcfs, 2, restaurantes);

        Assert.NotNull(reasignado);
        Assert.Equal(2, reasignado!.PedidoId);
    }

    [Fact]
    public void Fcfs_LiberarYReasignar_IdInexistente_LanzaExcepcion()
    {
        Assert.Throws<ArgumentException>(() =>
            new AsignadorFcfs().LiberarYReasignar(999, new[] { Crear(1, 3) }));
    }
}
