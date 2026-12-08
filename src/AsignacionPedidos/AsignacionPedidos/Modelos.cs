using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace AsignacionPedidos;

// ── Reloj simulable (punto 4) ─────────────────────────────────────────────────
// Permite inyectar un reloj falso en pruebas sin cambiar las firmas de los módulos.
public interface IReloj
{
    /// <summary>Instante actual en minutos (puede ser tiempo real convertido o simulado).</summary>
    double AhoraEnMinutos { get; }
}

/// <summary>Reloj real: convierte DateTime.UtcNow a minutos desde el inicio de la época Unix.</summary>
public sealed class RelojReal : IReloj
{
    public static readonly IReloj Instancia = new RelojReal();
    private RelojReal() { }
    public double AhoraEnMinutos =>
        (DateTime.UtcNow - DateTime.UnixEpoch).TotalMinutes;
}

// ─────────────────────────────────────────────────────────────────────────────

public class Restaurante
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public bool Disponible { get; set; } = true;

    private int _capacidadMaxima;
    public int CapacidadMaxima
    {
        get => _capacidadMaxima;
        set
        {
            if (value < 0)
                throw new ArgumentOutOfRangeException(nameof(CapacidadMaxima),
                    "La capacidad máxima no puede ser negativa.");
            _capacidadMaxima = value;
        }
    }

    public int PedidosActivos { get; set; }

    // El diccionario siempre usa OrdinalIgnoreCase.
    // Usa AgregarProducto para garantizar que las claves se normalizan (recorte de espacios).
    private readonly Dictionary<string, int> _tiemposPreparacion =
        new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, int> TiemposPreparacion
    {
        get => _tiemposPreparacion;
        set
        {
            _tiemposPreparacion.Clear();
            if (value == null) return;
            foreach (var kv in value)
                AgregarProducto(kv.Key, kv.Value);
        }
    }

    /// <summary>
    /// Registra un producto con su tiempo base de preparación (en minutos).
    /// Normaliza el nombre (recorta espacios, insensible a mayúsculas) y valida que el tiempo sea > 0.
    /// </summary>
    public void AgregarProducto(string nombre, int tiempoMinutos)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new ArgumentException("El nombre del producto no puede ser nulo o en blanco.",
                nameof(nombre));
        if (tiempoMinutos <= 0)
            throw new ArgumentOutOfRangeException(nameof(tiempoMinutos),
                $"El tiempo de preparación de '{nombre}' debe ser mayor que 0 (valor: {tiempoMinutos}).");
        _tiemposPreparacion[nombre.Trim()] = tiempoMinutos;
    }

    /// <summary>Devuelve true si el restaurante ofrece el producto (insensible a mayúsculas y espacios).</summary>
    public bool OfreceProducto(string producto) =>
        producto != null && _tiemposPreparacion.ContainsKey(producto.Trim());

    /// <summary>
    /// Devuelve el tiempo base (minutos) del producto.
    /// Lanza <see cref="ArgumentException"/> si el restaurante no lo ofrece.
    /// </summary>
    public int TiempoDeProducto(string producto)
    {
        if (producto == null) throw new ArgumentNullException(nameof(producto));
        var clave = producto.Trim();
        if (!_tiemposPreparacion.TryGetValue(clave, out var t))
            throw new ArgumentException(
                $"El restaurante '{Nombre}' no ofrece el producto '{producto}'.",
                nameof(producto));
        return t;
    }

    public bool TieneCapacidad => PedidosActivos < CapacidadMaxima;
    public double Carga => CapacidadMaxima == 0 ? 1.0 : (double)PedidosActivos / CapacidadMaxima;
}

public class Pedido
{
    public int Id { get; set; }

    // Producto simple (una sola entrada) o lista (varios productos).
    // Si Productos tiene al menos un elemento válido, Producto se ignora.
    public string Producto { get; set; } = "";
    public List<string>? Productos { get; set; }

    /// <summary>
    /// Tiempo máximo en minutos que el cliente acepta esperar desde que llega el pedido
    /// hasta que se le entrega (incluye espera en cola + preparación). SLA.
    /// Null = sin compromiso definido.
    /// </summary>
    public double? TiempoComprometido { get; set; }

    /// <summary>
    /// Momento de ingreso del pedido al sistema, en minutos (misma unidad que IReloj).
    /// Se asigna desde los asignadores al recibir el pedido.
    /// </summary>
    public double HoraIngresoMin { get; set; }

    public IReadOnlyList<string> ProductosEfectivos
    {
        get
        {
            List<string>? fuente = Productos is { Count: > 0 } ? Productos : null;

            if (fuente != null)
            {
                var invalidos = fuente.Where(p => string.IsNullOrWhiteSpace(p)).ToList();
                if (invalidos.Count > 0)
                    throw new ArgumentException(
                        "La lista de productos contiene elementos nulos o en blanco.",
                        nameof(Productos));
                return fuente.Select(p => p.Trim()).ToList();
            }

            if (string.IsNullOrWhiteSpace(Producto))
                throw new ArgumentException(
                    $"El pedido {Id} no tiene producto(s) definido(s). " +
                    "Establece Producto o Productos antes de procesarlo.",
                    nameof(Producto));

            return new[] { Producto.Trim() };
        }
    }

    public int? RestauranteElegidoId { get; set; }
}

public class Opcion
{
    public Restaurante Restaurante { get; set; } = null!;
    public double TiempoEstimado { get; set; }
    public double Carga { get; set; }
    public double Puntaje { get; set; }
}

public enum EstadoPedido { Asignado, EnEspera, SinOpciones }

public class Resultado
{
    public int PedidoId { get; set; }
    public EstadoPedido Estado { get; set; }
    public int? RestauranteId { get; set; }
    public string RestauranteNombre { get; set; } = "-";

    /// <summary>Tiempo estimado de preparación (minutos).</summary>
    public double TiempoEstimado { get; set; }
    public string Motivo { get; set; } = "";

    // ── Métricas para el Sprint 4 ──────────────────────────────────────────

    /// <summary>
    /// Tiempo que el pedido estuvo en cola antes de ser procesado (minutos).
    /// 0 si fue asignado directamente sin pasar por cola.
    /// Misma unidad que TiempoEstimado y TiempoComprometido.
    /// </summary>
    public double TiempoEsperaEnColaMin { get; set; }

    /// <summary>
    /// Indica si (espera en cola + tiempo estimado de preparación) está dentro del
    /// TiempoComprometido del pedido. Null si el pedido no tiene TiempoComprometido.
    /// </summary>
    public bool? DentroDelSLA { get; set; }

    /// <summary>
    /// Tiempo que tardó el motor de asignación en tomar la decisión (nanosegundos).
    /// Calculado con Stopwatch.ElapsedTicks * 1_000_000_000L / Stopwatch.Frequency.
    /// </summary>
    public long TiempoEjecucionNs { get; set; }

    public static Resultado Crear(Pedido pedido, EstadoPedido estado,
        Restaurante? restaurante, double tiempoEstimado, string motivo,
        long tiempoEjecucionNs = 0, double tiempoEsperaEnColaMin = 0)
    {
        // SLA: espera en cola + preparación <= TiempoComprometido
        bool? dentroDelSla = pedido.TiempoComprometido.HasValue
            ? (tiempoEsperaEnColaMin + tiempoEstimado) <= pedido.TiempoComprometido.Value
            : null;

        return new Resultado
        {
            PedidoId            = pedido.Id,
            Estado              = estado,
            RestauranteId       = restaurante?.Id,
            RestauranteNombre   = restaurante?.Nombre ?? "-",
            TiempoEstimado      = tiempoEstimado,
            Motivo              = motivo,
            TiempoEjecucionNs   = tiempoEjecucionNs,
            TiempoEsperaEnColaMin = tiempoEsperaEnColaMin,
            DentroDelSLA        = dentroDelSla,
        };
    }
}

// Pesos de la función multiobjetivo (en el Sprint 3 pasarán al Módulo 5).
// La validación de que sumen 1 se hace en ModuloEvaluador.Evaluar para evitar
// sumas intermedias inválidas al asignar los pesos de uno en uno.
public class ConfiguracionHeuristica
{
    private double _pesoTiempo = 0.6;
    private double _pesoCarga  = 0.4;

    public double PesoTiempo
    {
        get => _pesoTiempo;
        set
        {
            ValidarPeso(value, nameof(PesoTiempo));
            _pesoTiempo = value;
        }
    }

    public double PesoCarga
    {
        get => _pesoCarga;
        set
        {
            ValidarPeso(value, nameof(PesoCarga));
            _pesoCarga = value;
        }
    }

    private static void ValidarPeso(double valor, string nombre)
    {
        if (double.IsNaN(valor) || double.IsInfinity(valor) || valor < 0 || valor > 1)
            throw new ArgumentOutOfRangeException(nombre,
                $"El peso '{nombre}' debe ser un número entre 0 y 1 (valor recibido: {valor}).");
    }

    public double SumaPesos => _pesoTiempo + _pesoCarga;
}
