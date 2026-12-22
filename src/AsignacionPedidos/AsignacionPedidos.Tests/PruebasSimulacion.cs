using System;
using System.Collections.Generic;
using System.Linq;
using AsignacionPedidos;
using Xunit;

public class PruebasSimulacion
{
    private readonly SimuladorExperimentos _simulador = new();

    private static Restaurante CrearRest(int id, string nombre, int cap, int tiempoHamb)
    {
        var r = new Restaurante { Id = id, Nombre = nombre, CapacidadMaxima = cap, Disponible = true };
        r.AgregarProducto("Hamburguesa", tiempoHamb);
        return r;
    }

    [Fact]
    public void Simulador_EscenarioControladoAMano_CalculaColaEsperaYSlaExactos()
    {
        // Un solo restaurante con capacidad 1 y tiempo base 10 min.
        // Pedido 1 llega en t=0 → asignado (prep = 10 min, termina en t=10), SLA 15 → cumple
        // Pedido 2 llega en t=4 → encola; en t=10 se libera → espera=6 min, prep=10 min, total=16 min, SLA 15 → incumple
        var escenario = new EscenarioSimulacion
        {
            Codigo = "TEST",
            Nombre = "Controlado",
            Restaurantes = new List<Restaurante> { CrearRest(1, "Unico", cap: 1, tiempoHamb: 10) },
            Llegadas = new List<EventoLlegadaPedido>
            {
                new() { MinutoLlegada = 0, Pedido = new Pedido { Id = 1, Producto = "Hamburguesa", TiempoComprometido = 15 } },
                new() { MinutoLlegada = 4, Pedido = new Pedido { Id = 2, Producto = "Hamburguesa", TiempoComprometido = 15 } }
            }
        };

        var comp = _simulador.Comparar(escenario);

        foreach (var m in new[] { comp.Heuristica, comp.Fcfs })
        {
            Assert.Equal(2, m.TotalPedidos);
            Assert.Equal(2, m.PedidosAsignados);
            Assert.Equal(0, m.PedidosEnEsperaAlFinal);
            Assert.Equal(0, m.PedidosSinOpciones);
            Assert.Equal(1, m.PedidosQueEsperaronEnCola);
            Assert.Equal(3.0, m.TiempoPromedioEsperaEnColaMin, 3);         // (0 + 6) / 2
            Assert.Equal(6.0, m.TiempoPromedioEsperaSoloEncoladosMin, 3);
            Assert.Equal(6.0, m.TiempoMaximoEsperaEnColaMin, 3);
            Assert.Equal(10.0, m.TiempoPromedioPreparacionMin, 3);
            Assert.Equal(10.0, m.TiempoPromedioPreparacionRealMin, 3);
            Assert.Equal(13.0, m.TiempoPromedioTotalMin, 3);               // (10 + 16) / 2
            Assert.Equal(2, m.PedidosConSLA);
            Assert.Equal(1, m.PedidosDentroSLA);
            Assert.Equal(50.0, m.PorcentajeDentroSLA, 3);
            Assert.Equal(0, m.ViolacionesCapacidad);
            Assert.Equal(20.0, m.HorizonteSimuladoMin, 3);
        }
    }

    [Fact]
    public void Simulador_EsReproducibleConMismaSemilla()
    {
        var e1 = EscenariosSimulacion.CrearEscenario2HoraPico();
        var e2 = EscenariosSimulacion.CrearEscenario2HoraPico();

        var c1 = _simulador.Comparar(e1);
        var c2 = _simulador.Comparar(e2);

        Assert.Equal(c1.Heuristica.TiempoPromedioEsperaEnColaMin, c2.Heuristica.TiempoPromedioEsperaEnColaMin, 6);
        Assert.Equal(c1.Heuristica.TiempoPromedioTotalMin, c2.Heuristica.TiempoPromedioTotalMin, 6);
        Assert.Equal(c1.Heuristica.PorcentajeDentroSLA, c2.Heuristica.PorcentajeDentroSLA, 6);
        Assert.Equal(c1.Heuristica.DesviacionEstandarCarga, c2.Heuristica.DesviacionEstandarCarga, 6);
        Assert.Equal(c1.Fcfs.TiempoPromedioTotalMin, c2.Fcfs.TiempoPromedioTotalMin, 6);
    }

    [Fact]
    public void Simulador_NoMutaElEscenarioOriginal()
    {
        var escenario = EscenariosSimulacion.CrearEscenario1DemandaBaja();
        int pedidosAntes = escenario.Llegadas.Count;
        var activosAntes = escenario.Restaurantes.Select(r => r.PedidosActivos).ToList();

        _ = _simulador.Comparar(escenario);

        Assert.Equal(pedidosAntes, escenario.Llegadas.Count);
        Assert.Equal(activosAntes, escenario.Restaurantes.Select(r => r.PedidosActivos).ToList());
    }

    [Fact]
    public void TodosLosEscenarios_CumplenConservacionDePedidosYCapacidadREQ03()
    {
        var escenarios = EscenariosSimulacion.ObtenerTodos();
        var resultados = _simulador.CompararTodos(escenarios);

        Assert.Equal(5, resultados.Count);

        foreach (var comp in resultados)
        {
            foreach (var m in new[] { comp.Heuristica, comp.Fcfs })
            {
                Assert.Equal(0, m.ViolacionesCapacidad);
                Assert.Equal(m.TotalPedidos, m.PedidosAsignados + m.PedidosEnEsperaAlFinal + m.PedidosSinOpciones);
                Assert.Equal(0, m.PedidosEnEsperaAlFinal);
                Assert.True(m.TotalDecisionesMotor >= m.TotalPedidos);
                Assert.True(m.TiempoEjecucionPromedioNs >= 0);
            }
        }
    }

    [Fact]
    public void Escenario3_Asimetrico_HeuristicaEquilibraMejorLaCargaQueFcfs()
    {
        var e3 = EscenariosSimulacion.CrearEscenario3CuelloDeBotellaAsimetrico();
        var comp = _simulador.Comparar(e3);

        Assert.True(comp.Heuristica.DesviacionEstandarCarga < comp.Fcfs.DesviacionEstandarCarga,
            $"Se esperaba menor desviación de carga en Heurística ({comp.Heuristica.DesviacionEstandarCarga:F4}) " +
            $"que en FCFS ({comp.Fcfs.DesviacionEstandarCarga:F4}).");
        Assert.True(comp.ReduccionDesviacionCargaPct > 0);
    }

    [Fact]
    public void Escenario4_PreferenciaMixta_RespetaEleccionDelClienteEnAmbosMetodos()
    {
        var e4 = EscenariosSimulacion.CrearEscenario4PreferenciaMixtaYCombos();
        var comp = _simulador.Comparar(e4);

        var preferencias = e4.Llegadas
            .Where(l => l.Pedido.RestauranteElegidoId.HasValue)
            .ToDictionary(l => l.Pedido.Id, l => l.Pedido.RestauranteElegidoId!.Value);

        Assert.NotEmpty(preferencias);

        foreach (var m in new[] { comp.Heuristica, comp.Fcfs })
        {
            foreach (var (pedidoId, restEsperado) in preferencias)
            {
                var r = m.ResultadosFinales.Single(x => x.PedidoId == pedidoId);
                Assert.Equal(EstadoPedido.Asignado, r.Estado);
                Assert.Equal(restEsperado, r.RestauranteId);
            }
        }
    }

    [Fact]
    public void AnalisisSensibilidadM5_EvaluaLosTresPerfilesOperativos()
    {
        var e2 = EscenariosSimulacion.CrearEscenario2HoraPico();
        var perfiles = EscenariosSimulacion.PerfilesOperativosM5();

        var resultados = _simulador.EjecutarAnalisisSensibilidad(e2, perfiles);

        Assert.Equal(3, resultados.Count);
        Assert.All(resultados, r =>
        {
            Assert.Equal(e2.Llegadas.Count, r.Metricas.PedidosAsignados);
            Assert.Equal(0, r.Metricas.ViolacionesCapacidad);
        });

        var horaPico = resultados.Single(r => r.PesoCarga == 0.80);
        var express  = resultados.Single(r => r.PesoTiempo == 0.85);
        Assert.True(horaPico.Metricas.DesviacionEstandarCarga <= express.Metricas.DesviacionEstandarCarga + 0.05);
    }

    [Fact]
    public void Escenario5_Estres500Pedidos_CumpleEficienciaISO25010()
    {
        var e5 = EscenariosSimulacion.CrearEscenario5EstresYEscalabilidad();
        var comp = _simulador.Comparar(e5);

        Assert.Equal(500, comp.Heuristica.PedidosAsignados);
        Assert.Equal(500, comp.Fcfs.PedidosAsignados);
        Assert.True(comp.Heuristica.TiempoEjecucionTotalMs < 500.0,
            $"Tiempo total heurística demasiado alto: {comp.Heuristica.TiempoEjecucionTotalMs:F2} ms");
    }

    [Fact]
    public void ExportarCsv_GeneraEncabezadoYDosFilasPorEscenario()
    {
        var comparaciones = _simulador.CompararTodos(new[]
        {
            EscenariosSimulacion.CrearEscenario1DemandaBaja(),
            EscenariosSimulacion.CrearEscenario3CuelloDeBotellaAsimetrico()
        });

        string csv = SimuladorExperimentos.ExportarComparacionesCsv(comparaciones);
        var lineas = csv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(5, lineas.Length);
        Assert.StartsWith("Escenario,Nombre,Metodo,", lineas[0]);
        Assert.Contains("FCFS", csv);
        Assert.Contains("Heurística", csv);
    }

    [Fact]
    public void Simulador_PesosInvalidos_LanzaInvalidOperationException()
    {
        var e1 = EscenariosSimulacion.CrearEscenario1DemandaBaja();
        var configInvalida = new ConfiguracionHeuristica { PesoTiempo = 0.7, PesoCarga = 0.7 };

        Assert.Throws<InvalidOperationException>(() => _simulador.Comparar(e1, configInvalida));
    }

    [Fact]
    public void Simulador_MinutoLlegadaNegativo_LanzaExcepcion()
    {
        var escenario = new EscenarioSimulacion
        {
            Codigo = "NEG",
            Restaurantes = new List<Restaurante> { CrearRest(1, "R1", 2, 10) },
            Llegadas = new List<EventoLlegadaPedido>
            {
                new() { MinutoLlegada = -1.0, Pedido = new Pedido { Id = 1, Producto = "Hamburguesa" } }
            }
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => _simulador.Comparar(escenario));
    }

    // ── Nuevas pruebas: variación ±20 % (CR-3) y réplicas multi-semilla (30) ──

    [Fact]
    public void Simulador_ConVariacion20Pct_EsReproducibleYDesacoplaEstimadoDeReal()
    {
        var e2a = EscenariosSimulacion.CrearEscenario2HoraPico(semilla: 202);
        var e2b = EscenariosSimulacion.CrearEscenario2HoraPico(semilla: 202);

        var c1 = _simulador.Comparar(e2a, variacionTiempoReal: 0.20);
        var c2 = _simulador.Comparar(e2b, variacionTiempoReal: 0.20);

        Assert.Equal(0.20, c1.VariacionTiempoReal, 6);
        Assert.Equal(c1.Heuristica.TiempoPromedioTotalMin, c2.Heuristica.TiempoPromedioTotalMin, 6);
        Assert.Equal(c1.Heuristica.PorcentajeDentroSLA, c2.Heuristica.PorcentajeDentroSLA, 6);
        Assert.Equal(0, c1.Heuristica.ViolacionesCapacidad);
        Assert.Equal(0, c1.Fcfs.ViolacionesCapacidad);
        // Con ±20 % el tiempo real promedio difiere ligeramente del estimado (o queda acotado en [0.8, 1.2])
        Assert.InRange(c1.Heuristica.TiempoPromedioPreparacionRealMin,
            c1.Heuristica.TiempoPromedioPreparacionMin * 0.80,
            c1.Heuristica.TiempoPromedioPreparacionMin * 1.20);
    }

    [Fact]
    public void Simulador_MultiSemilla30Corridas_CalculaPromedioYRangoSinViolaciones()
    {
        var res = _simulador.CompararMultiSemilla(
            EscenariosSimulacion.CrearEscenario2HoraPico,
            cantidadSemillas: 30,
            variacionTiempoReal: 0.20,
            semillaBase: 202);

        Assert.Equal(30, res.CantidadSemillas);
        Assert.Equal(30, res.Corridas.Count);
        Assert.Equal(0, res.Heuristica.TotalViolacionesCapacidad);
        Assert.Equal(0, res.Fcfs.TotalViolacionesCapacidad);

        // Rango válido: Min <= Promedio <= Max
        Assert.True(res.Heuristica.PorcentajeDentroSLA.Min <= res.Heuristica.PorcentajeDentroSLA.Promedio);
        Assert.True(res.Heuristica.PorcentajeDentroSLA.Promedio <= res.Heuristica.PorcentajeDentroSLA.Max);
        Assert.True(res.Heuristica.DesviacionCargaPct.Promedio < res.Fcfs.DesviacionCargaPct.Promedio);
    }

    [Fact]
    public void Simulador_SensibilidadMultiSemilla_EvaluaLosTresPerfilesM5()
    {
        var perfiles = EscenariosSimulacion.PerfilesOperativosM5();
        var res = _simulador.EjecutarSensibilidadMultiSemilla(
            EscenariosSimulacion.CrearEscenario2HoraPico,
            perfiles,
            cantidadSemillas: 10,
            variacionTiempoReal: 0.20,
            semillaBase: 202);

        Assert.Equal(3, res.Count);
        Assert.All(res, p =>
        {
            Assert.Equal(10, p.Resumen.CantidadSemillas);
            Assert.Equal(0, p.Resumen.TotalViolacionesCapacidad);
            Assert.True(p.Resumen.TiempoTotalMin.Min <= p.Resumen.TiempoTotalMin.Max);
        });
    }

    [Fact]
    public void ExportarMultiSemillaCsv_GeneraEncabezadoYFilasCorrectas()
    {
        var res = new List<ResultadoMultiSemilla>
        {
            _simulador.CompararMultiSemilla(EscenariosSimulacion.CrearEscenario1DemandaBaja, cantidadSemillas: 5, variacionTiempoReal: 0.20, semillaBase: 101)
        };

        string csv = SimuladorExperimentos.ExportarMultiSemillaCsv(res);
        var lineas = csv.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(3, lineas.Length); // 1 encabezado + 2 métodos
        Assert.StartsWith("Escenario,Nombre,Semillas,VariacionPrepPct,", lineas[0]);
    }

    [Fact]
    public void Simulador_VariacionTiempoRealInvalida_LanzaExcepcion()
    {
        var e1 = EscenariosSimulacion.CrearEscenario1DemandaBaja();
        Assert.Throws<ArgumentOutOfRangeException>(() => _simulador.Comparar(e1, variacionTiempoReal: -0.1));
        Assert.Throws<ArgumentOutOfRangeException>(() => _simulador.Comparar(e1, variacionTiempoReal: 1.0));
    }

    [Fact]
    public void Escenario6_Saturacion1000_NoViolaCapacidad()
    {
        var e6 = EscenariosSimulacion.CrearEscenario6Saturacion1000();

        Assert.Equal(1000, e6.Llegadas.Count);
        Assert.Equal(20, e6.Restaurantes.Count);

        var comp = _simulador.Comparar(e6);

        Assert.Equal(1000, comp.Heuristica.TotalPedidos);
        Assert.Equal(1000, comp.Fcfs.TotalPedidos);
        Assert.Equal(0, comp.Heuristica.ViolacionesCapacidad);
        Assert.Equal(0, comp.Fcfs.ViolacionesCapacidad);
    }
}
