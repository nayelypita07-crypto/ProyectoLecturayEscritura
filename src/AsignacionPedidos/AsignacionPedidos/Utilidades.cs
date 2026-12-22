using System.Diagnostics;

namespace AsignacionPedidos;

/// <summary>Helpers de medición compartidos entre los asignadores y M4.</summary>
internal static class Utilidades
{
    /// <summary>Convierte ticks de Stopwatch a nanosegundos.</summary>
    public static long TicksANs(long ticks) =>
        (long)(ticks * 1_000_000_000.0 / Stopwatch.Frequency);
}
