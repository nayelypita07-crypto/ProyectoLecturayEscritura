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
        // R1 capacidad 2, dos pedidos en cola sin preferencia
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var asignador = new AsignadorHeuristico();

        asignador.Asignar(Hamburguesa(id: 1), restaurantes);
        asignador.Asignar(Hamburguesa(id: 2), restaurantes);
        Assert.Equal(2, asignador.ModuloCapacidad.ColaEspera.Count);

        // Aumentamos capacidad de R1 a 3 para que ambos puedan entrar en una sola liberación
        r1.CapacidadMaxima = 3;
        var resultados = asignador.LiberarYReasignar(1, restaurantes);

        // Ambos pedidos deben haberse asignado en este único llamado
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
        // Verifica que la fórmula ns da un valor positivo real (no 0 ni negativo)
        var r1 = Crear(1, 3);
        var heuristica = new AsignadorHeuristico().Asignar(Hamburguesa(id: 1), new[] { r1 });
        var r2 = Crear(1, 3); // restaurante fresco para FCFS
        var fcfs = new AsignadorFcfs().Asignar(Hamburguesa(id: 2), new[] { r2 });

        Assert.True(heuristica.TiempoEjecucionNs > 0,
            $"Heurística: TiempoEjecucionNs={heuristica.TiempoEjecucionNs}");
        Assert.True(fcfs.TiempoEjecucionNs > 0,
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
    public void Resultado_DentroDelSLA_EsNullSinTiempoComprometido()
    {
        var r1 = Crear(1, 3);
        var resultado = new AsignadorHeuristico().Asignar(Hamburguesa(), new[] { r1 });
        Assert.Null(resultado.DentroDelSLA);
    }

    [Fact]
    public void Fcfs_TiempoEsperaEnColaMin_EsPropagadoAlReasignar()
    {
        // Verifica que FCFS también calcula TiempoEsperaEnColaMin (≠ 0) al reasignar
        var reloj = new RelojFijo { AhoraEnMinutos = 0 };
        var r1 = Crear(1, 1, activos: 1);
        var restaurantes = new List<Restaurante> { r1 };
        var fcfs = new AsignadorFcfs(reloj);

        fcfs.Asignar(Hamburguesa(id: 1), restaurantes);

        reloj.AhoraEnMinutos = 5.0; // 5 minutos después
        var reasignados = fcfs.LiberarYReasignar(1, restaurantes);

        Assert.Single(reasignados);
        Assert.True(reasignados[0].TiempoEsperaEnColaMin >= 4.9,
            $"TiempoEsperaEnColaMin={reasignados[0].TiempoEsperaEnColaMin}");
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
