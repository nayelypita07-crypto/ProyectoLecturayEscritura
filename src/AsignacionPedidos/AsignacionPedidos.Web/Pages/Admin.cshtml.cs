using AsignacionPedidos;
using AsignacionPedidos.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AsignacionPedidos.Web.Pages;

public class AdminModel : PageModel
{
    private readonly ModuloConfiguracion _configService;
    private readonly RepositorioPedidosHibrido _repoHibrido;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SimuladorExperimentos _simulador = new();

    public ModuloInterfaz Interfaz { get; }
    public int PorcentajeTiempo { get; private set; }
    public string? MensajePolitica { get; set; }
    public string? MensajeDemo { get; set; }
    public string? MensajeErrorDemo { get; set; }

    // Parte A: comparación de los 3 modos en E2 o E6 (30 semillas, ±20%)
    public string EscenarioComparacion { get; private set; } = "E2";
    public List<ResultadoSensibilidadMultiSemilla> ComparacionModos { get; private set; } = new();

    // Parte B: demostración con clientes reales contra PostgreSQL y MongoDB
    public string ModoDemoSeleccionado { get; private set; } = "Equilibrado";
    public int CantidadClientesDemo { get; private set; } = 30;
    public bool EjecutarEnParalelo { get; private set; } = true;
    public ResumenDemoDb? ResumenDemo { get; private set; }

    public AdminModel(
        ModuloConfiguracion configService,
        ModuloInterfaz interfaz,
        RepositorioPedidosHibrido repoHibrido,
        IServiceScopeFactory scopeFactory)
    {
        _configService = configService;
        Interfaz = interfaz;
        _repoHibrido = repoHibrido;
        _scopeFactory = scopeFactory;
    }

    private IActionResult? ValidarRolAdmin()
    {
        var rol = HttpContext.Session.GetString(LoginModel.RolSessionKey);
        if (string.IsNullOrEmpty(rol) || rol != "Admin")
            return RedirectToPage("/Login");

        return null;
    }

    public IActionResult OnGet(string? escenario = null)
    {
        var denegado = ValidarRolAdmin();
        if (denegado != null) return denegado;

        EscenarioComparacion = NormalizarEscenario(escenario);
        CargarEstado();
        return Page();
    }

    public IActionResult OnPostAplicarPolitica(int porcentajeTiempo, string? escenario = null)
    {
        var denegado = ValidarRolAdmin();
        if (denegado != null) return denegado;

        EscenarioComparacion = NormalizarEscenario(escenario);
        var clamped = Math.Clamp(porcentajeTiempo, 0, 100);
        _configService.ActualizarPesosPorcentaje(clamped);
        MensajePolitica = $"Política actualizada: {clamped}% rapidez de entrega y {100 - clamped}% cuidado de cocina.";
        CargarEstado();
        return Page();
    }

    public async Task<IActionResult> OnPostEjecutarDemoAsync(
        string modoDemo,
        int cantidadClientes,
        bool paralelo,
        string? escenario = null)
    {
        var denegado = ValidarRolAdmin();
        if (denegado != null) return denegado;

        EscenarioComparacion = NormalizarEscenario(escenario);
        ModoDemoSeleccionado = string.IsNullOrWhiteSpace(modoDemo) ? "Equilibrado" : modoDemo;
        CantidadClientesDemo = Math.Clamp(cantidadClientes, 1, 1000);
        EjecutarEnParalelo = paralelo;

        var (w1Demo, w2Demo) = ResolverPesosModo(ModoDemoSeleccionado);
        double w1Anterior = _configService.ConfiguracionActual.PesoTiempo;
        double w2Anterior = _configService.ConfiguracionActual.PesoCarga;

        Interfaz.RefrescarDesdeBases();
        var catalogo = Interfaz.ObtenerCatalogoProductos();
        var idsRestaurantes = Interfaz.Restaurantes.Select(r => r.Id).ToList();

        if (catalogo.Count == 0 || idsRestaurantes.Count == 0)
        {
            MensajeErrorDemo = "No hay productos o restaurantes disponibles en la base de datos para ejecutar la demostración.";
            CargarEstado();
            return Page();
        }

        // Genera la lista de pedidos antes de lanzar tareas para evitar acceso concurrente a Random
        var rng = new Random();
        var solicitudes = new List<(string Producto, int? RestauranteElegidoId)>(CantidadClientesDemo);
        for (int i = 0; i < CantidadClientesDemo; i++)
        {
            string producto = catalogo[rng.Next(catalogo.Count)];
            int? elegido = rng.NextDouble() < 0.15 ? idsRestaurantes[rng.Next(idsRestaurantes.Count)] : null;
            solicitudes.Add((producto, elegido));
        }

        // Aplica los pesos del modo elegido durante la demo y restaura los originales al terminar
        _configService.ActualizarPesos(w1Demo, w2Demo);
        try
        {
            if (EjecutarEnParalelo)
            {
                var opciones = new ParallelOptions { MaxDegreeOfParallelism = 32 };
                await Parallel.ForEachAsync(solicitudes, opciones, (sol, _) =>
                {
                    using var scope = _scopeFactory.CreateScope();
                    var interfazScope = scope.ServiceProvider.GetRequiredService<ModuloInterfaz>();
                    interfazScope.ConfirmarPedido(sol.Producto, sol.RestauranteElegidoId);
                    return ValueTask.CompletedTask;
                });
            }
            else
            {
                foreach (var sol in solicitudes)
                {
                    using var scope = _scopeFactory.CreateScope();
                    var interfazScope = scope.ServiceProvider.GetRequiredService<ModuloInterfaz>();
                    interfazScope.ConfirmarPedido(sol.Producto, sol.RestauranteElegidoId);
                }
            }
        }
        finally
        {
            _configService.ActualizarPesos(w1Anterior, w2Anterior);
        }

        ResumenDemo = _repoHibrido.ObtenerResumenDemoEnDb();
        MensajeDemo = $"Demostración completada: {CantidadClientesDemo} clientes en modo {ModoDemoSeleccionado} " +
                      $"({(EjecutarEnParalelo ? "paralelo, máx. 32" : "secuencial")}). Pesos previos restaurados.";
        CargarEstado();
        return Page();
    }

    public IActionResult OnPostReiniciarEntorno(bool confirmarReinicio, string? escenario = null)
    {
        var denegado = ValidarRolAdmin();
        if (denegado != null) return denegado;

        EscenarioComparacion = NormalizarEscenario(escenario);

        if (!confirmarReinicio)
        {
            MensajeErrorDemo = "Debes marcar la casilla de confirmación antes de reiniciar el entorno de pruebas.";
            CargarEstado();
            return Page();
        }

        _repoHibrido.ReiniciarEntornoPruebasEnDb();
        ResumenDemo = _repoHibrido.ObtenerResumenDemoEnDb();
        MensajeDemo = "Entorno de pruebas reiniciado: todos los pedidos fueron eliminados y pedidos_activos se restableció a 0.";
        CargarEstado();
        return Page();
    }

    private void CargarEstado()
    {
        Interfaz.RefrescarDesdeBases();
        PorcentajeTiempo = _configService.ObtenerPorcentajeTiempo();
        CargarComparacionModos();
    }

    private void CargarComparacionModos()
    {
        Func<int, EscenarioSimulacion> fabrica = EscenarioComparacion == "E6"
            ? EscenariosSimulacion.CrearEscenario6Saturacion1000
            : EscenariosSimulacion.CrearEscenario2HoraPico;
        int semillaBase = EscenarioComparacion == "E6" ? 606 : 202;

        ComparacionModos = _simulador.EjecutarSensibilidadMultiSemilla(
            fabrica,
            EscenariosSimulacion.PerfilesOperativosM5(),
            cantidadSemillas: 30,
            variacionTiempoReal: 0.20,
            semillaBase: semillaBase);
    }

    private static string NormalizarEscenario(string? escenario) =>
        string.Equals(escenario?.Trim(), "E6", StringComparison.OrdinalIgnoreCase) ? "E6" : "E2";

    private static (double W1, double W2) ResolverPesosModo(string modo) => modo switch
    {
        "Hora Pico" => (0.20, 0.80),
        "Entrega Rápida" => (0.85, 0.15),
        _ => (0.60, 0.40)
    };
}
