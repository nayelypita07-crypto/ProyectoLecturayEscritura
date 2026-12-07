using System.Collections.Generic;

namespace AsignacionPedidos;

public class Restaurante
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
    public bool Disponible { get; set; } = true;
    public int CapacidadMaxima { get; set; }
    public int PedidosActivos { get; set; }

    // Minutos de preparación por producto (los declara cada restaurante)
    public Dictionary<string, int> TiemposPreparacion { get; set; } = new();

    public bool OfreceProducto(string producto) => TiemposPreparacion.ContainsKey(producto);
    public bool TieneCapacidad => PedidosActivos < CapacidadMaxima;
    public double Carga => CapacidadMaxima == 0 ? 1.0 : (double)PedidosActivos / CapacidadMaxima;
}

public class Pedido
{
    public int Id { get; set; }
    public string Producto { get; set; } = "";
    public int? RestauranteElegidoId { get; set; } // si el cliente eligió uno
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
    public double TiempoEstimado { get; set; }
    public string Motivo { get; set; } = "";

    public static Resultado Crear(Pedido pedido, EstadoPedido estado,
        Restaurante? restaurante, double tiempo, string motivo) => new()
    {
        PedidoId = pedido.Id,
        Estado = estado,
        RestauranteId = restaurante?.Id,
        RestauranteNombre = restaurante?.Nombre ?? "-",
        TiempoEstimado = tiempo,
        Motivo = motivo
    };
}

// Pesos de la función multiobjetivo (en el Sprint 3 pasarán al Módulo 5)
public class ConfiguracionHeuristica
{
    public double PesoTiempo { get; set; } = 0.6;
    public double PesoCarga { get; set; } = 0.4;
}
