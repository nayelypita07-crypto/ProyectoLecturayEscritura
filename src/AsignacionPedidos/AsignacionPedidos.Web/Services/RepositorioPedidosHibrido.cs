using AsignacionPedidos;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Npgsql;

namespace AsignacionPedidos.Web.Services;

public record ComandaCocina(
    int PedidoId,
    int RestauranteId,
    string Producto,
    double TiempoEstimado,
    string Estado,
    string Motivo
);

public record ResumenRestauranteDemo(
    int RestauranteId,
    string Nombre,
    int CapacidadMaxima,
    int PedidosActivos,
    int PedidosAsignados,
    int PedidosEnEspera
);

public record ResumenDemoDb(
    List<ResumenRestauranteDemo> PorRestaurante,
    int TotalAsignados,
    int TotalEnEspera,
    int TotalEnEsperaSinRestaurante,
    int TotalSinOpciones,
    double TiempoEstimadoPromedioMin,
    double DesviacionOcupacionPct
);

public class ProductoCatalogo
{
    [BsonElement("nombre")]
    public string Nombre { get; set; } = "";

    [BsonElement("tiempoPreparacionMin")]
    public int TiempoPreparacionMin { get; set; }

    [BsonElement("precio")]
    public decimal Precio { get; set; }

    [BsonElement("imagenBase64")]
    public string ImagenBase64 { get; set; } = "";
}

public class CatalogoRestauranteDoc
{
    [BsonId]
    public ObjectId Id { get; set; }

    [BsonElement("restauranteId")]
    public int RestauranteId { get; set; }

    [BsonElement("imagenLogoBase64")]
    public string ImagenLogoBase64 { get; set; } = "";

    [BsonElement("productos")]
    public List<ProductoCatalogo> Productos { get; set; } = new();
}

public class RepositorioPedidosHibrido
{
    private readonly string _postgresConn;
    private readonly IMongoCollection<CatalogoRestauranteDoc> _catalogos;

    public RepositorioPedidosHibrido(IConfiguration config, IMongoDatabase mongoDb)
    {
        _postgresConn = config.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Falta la cadena de conexión Postgres.");
        _catalogos = mongoDb.GetCollection<CatalogoRestauranteDoc>("catalogos_restaurantes");
    }

    public Dictionary<int, string> LogosPorRestaurante { get; private set; } = new();
    public Dictionary<int, Dictionary<string, string>> ImagenesPorRestauranteProducto { get; private set; } = new();
    public Dictionary<int, Dictionary<string, decimal>> PreciosPorRestauranteProducto { get; private set; } = new();

    public List<Restaurante> ObtenerRestaurantesCompletos()
    {
        var restaurantes = new List<Restaurante>();

        using var conn = new NpgsqlConnection(_postgresConn);
        conn.Open();

        using var cmd = new NpgsqlCommand(
            "SELECT id, nombre, disponible, capacidad_maxima, pedidos_activos FROM restaurantes ORDER BY id", conn);
        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            restaurantes.Add(new Restaurante
            {
                Id = reader.GetInt32(0),
                Nombre = reader.GetString(1),
                Disponible = reader.GetBoolean(2),
                CapacidadMaxima = reader.GetInt32(3),
                PedidosActivos = reader.GetInt32(4)
            });
        }

        var docs = _catalogos.Find(_ => true).ToList();
        var logos = new Dictionary<int, string>();
        var imgs = new Dictionary<int, Dictionary<string, string>>();
        var precios = new Dictionary<int, Dictionary<string, decimal>>();

        foreach (var r in restaurantes)
        {
            var cat = docs.FirstOrDefault(d => d.RestauranteId == r.Id);
            logos[r.Id] = cat?.ImagenLogoBase64 ?? "";

            var dictTiempos = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var dictImgs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var dictPrecios = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

            if (cat != null)
            {
                foreach (var p in cat.Productos)
                {
                    if (string.IsNullOrWhiteSpace(p.Nombre)) continue;
                    var tiempoValido = p.TiempoPreparacionMin > 0 ? p.TiempoPreparacionMin : 1;
                    dictTiempos[p.Nombre] = tiempoValido;
                    dictImgs[p.Nombre] = p.ImagenBase64 ?? "";
                    dictPrecios[p.Nombre] = p.Precio;
                }
            }

            r.TiemposPreparacion = dictTiempos;
            imgs[r.Id] = dictImgs;
            precios[r.Id] = dictPrecios;
        }

        LogosPorRestaurante = logos;
        ImagenesPorRestauranteProducto = imgs;
        PreciosPorRestauranteProducto = precios;

        return restaurantes;
    }

    public List<ComandaCocina> ObtenerComandasActivasPorRestaurante(int restauranteId, int limite = 10)
    {
        var comandas = new List<ComandaCocina>();

        using var conn = new NpgsqlConnection(_postgresConn);
        conn.Open();

        using var cmd = new NpgsqlCommand(@"
            SELECT id, producto, tiempo_estimado, estado, COALESCE(motivo, '')
            FROM pedidos
            WHERE restaurante_asignado_id = @restId
              AND LOWER(estado) = 'asignado'
            ORDER BY id ASC
            LIMIT @lim", conn);
        cmd.Parameters.AddWithValue("restId", restauranteId);
        cmd.Parameters.AddWithValue("lim", limite);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            comandas.Add(new ComandaCocina(
                PedidoId: reader.GetInt32(0),
                RestauranteId: restauranteId,
                Producto: reader.IsDBNull(1) ? "Plato" : reader.GetString(1),
                TiempoEstimado: reader.IsDBNull(2) ? 0 : reader.GetDouble(2),
                Estado: reader.IsDBNull(3) ? "Asignado" : reader.GetString(3),
                Motivo: reader.IsDBNull(4) ? "" : reader.GetString(4)
            ));
        }

        return comandas;
    }

    public bool DespacharComandaEnDb(int restauranteId, int pedidoId)
    {
        using var conn = new NpgsqlConnection(_postgresConn);
        conn.Open();
        using var tx = conn.BeginTransaction();

        int filasAfectadas;
        using (var cmdPed = new NpgsqlCommand(@"
            UPDATE pedidos
            SET estado = 'Despachado',
                motivo = 'Despachado desde estación de cocina'
            WHERE id = @pedidoId
              AND restaurante_asignado_id = @restId
              AND LOWER(estado) = 'asignado'", conn, tx))
        {
            cmdPed.Parameters.AddWithValue("pedidoId", pedidoId);
            cmdPed.Parameters.AddWithValue("restId", restauranteId);
            filasAfectadas = cmdPed.ExecuteNonQuery();
        }

        if (filasAfectadas > 0)
        {
            using var cmdRest = new NpgsqlCommand(@"
                UPDATE restaurantes
                SET pedidos_activos = GREATEST(0, pedidos_activos - 1)
                WHERE id = @restId", conn, tx);
            cmdRest.Parameters.AddWithValue("restId", restauranteId);
            cmdRest.ExecuteNonQuery();
        }

        tx.Commit();
        return filasAfectadas > 0;
    }

    public void ActualizarCatalogoYEstadoRestaurante(
        int restauranteId,
        int capacidadMaxima,
        bool disponible,
        Dictionary<string, int>? nuevosTiempos,
        Dictionary<string, decimal>? nuevosPrecios,
        Dictionary<string, string>? nuevasImagenesProductos,
        string? nuevoLogoDataUrl)
    {
        using var conn = new NpgsqlConnection(_postgresConn);
        conn.Open();

        using var cmd = new NpgsqlCommand(@"
            UPDATE restaurantes
            SET capacidad_maxima = @cap,
                disponible = @disp,
                pedidos_activos = LEAST(pedidos_activos, @cap)
            WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("cap", Math.Max(1, capacidadMaxima));
        cmd.Parameters.AddWithValue("disp", disponible);
        cmd.Parameters.AddWithValue("id", restauranteId);
        cmd.ExecuteNonQuery();

        var doc = _catalogos.Find(d => d.RestauranteId == restauranteId).FirstOrDefault()
                  ?? new CatalogoRestauranteDoc { RestauranteId = restauranteId };

        if (!string.IsNullOrWhiteSpace(nuevoLogoDataUrl))
        {
            doc.ImagenLogoBase64 = nuevoLogoDataUrl;
        }

        foreach (var prod in doc.Productos)
        {
            if (nuevosTiempos != null && nuevosTiempos.TryGetValue(prod.Nombre, out var t) && t >= 1)
                prod.TiempoPreparacionMin = t;

            if (nuevosPrecios != null && nuevosPrecios.TryGetValue(prod.Nombre, out var pr) && pr >= 0)
                prod.Precio = pr;

            if (nuevasImagenesProductos != null &&
                nuevasImagenesProductos.TryGetValue(prod.Nombre, out var img) &&
                !string.IsNullOrWhiteSpace(img))
            {
                prod.ImagenBase64 = img;
            }
        }

        if (doc.Id == ObjectId.Empty)
            _catalogos.InsertOne(doc);
        else
            _catalogos.ReplaceOne(d => d.Id == doc.Id, doc);
    }

    public void LiberarPedidoEnDb(int restauranteId)
    {
        using var conn = new NpgsqlConnection(_postgresConn);
        conn.Open();

        using var cmd = new NpgsqlCommand(@"
            UPDATE restaurantes
            SET pedidos_activos = GREATEST(0, pedidos_activos - 1)
            WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", restauranteId);
        cmd.ExecuteNonQuery();
    }

    public List<Resultado> ObtenerHistorialReciente(int limite = 20)
    {
        var lista = new List<Resultado>();
        var nombresRestaurantes = new Dictionary<int, string>();

        using var conn = new NpgsqlConnection(_postgresConn);
        conn.Open();

        using (var cmdRest = new NpgsqlCommand("SELECT id, nombre FROM restaurantes", conn))
        using (var rRest = cmdRest.ExecuteReader())
        {
            while (rRest.Read())
                nombresRestaurantes[rRest.GetInt32(0)] = rRest.GetString(1);
        }

        using var cmd = new NpgsqlCommand(@"
            SELECT id, producto, restaurante_asignado_id, estado, tiempo_estimado, motivo
            FROM pedidos
            ORDER BY id DESC
            LIMIT @lim", conn);
        cmd.Parameters.AddWithValue("lim", limite);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            int pedidoId = reader.GetInt32(0);
            int? asignadoId = reader.IsDBNull(2) ? null : reader.GetInt32(2);
            string estadoStr = reader.IsDBNull(3) ? "" : reader.GetString(3);
            double tiempo = reader.IsDBNull(4) ? 0 : reader.GetDouble(4);
            string motivo = reader.IsDBNull(5) ? "" : reader.GetString(5);

            if (!Enum.TryParse<EstadoPedido>(estadoStr, ignoreCase: true, out var estado))
                estado = EstadoPedido.SinOpciones;

            string nombreRest = asignadoId.HasValue && nombresRestaurantes.TryGetValue(asignadoId.Value, out var nom)
                ? nom
                : "-";

            lista.Add(new Resultado
            {
                PedidoId = pedidoId,
                Estado = estado,
                RestauranteId = asignadoId,
                RestauranteNombre = nombreRest,
                TiempoEstimado = tiempo,
                Motivo = motivo
            });
        }

        return lista;
    }

    public void GuardarResultadoPedido(Pedido pedido, Resultado resultado)
    {
        using var conn = new NpgsqlConnection(_postgresConn);
        conn.Open();
        using var tx = conn.BeginTransaction();

        using (var cmd = new NpgsqlCommand(@"
            INSERT INTO pedidos (producto, restaurante_elegido_id, restaurante_asignado_id, estado, tiempo_estimado, motivo)
            VALUES (@prod, @elegido, @asignado, @estado, @tiempo, @motivo)
            RETURNING id", conn, tx))
        {
            cmd.Parameters.AddWithValue("prod", pedido.Producto);
            cmd.Parameters.AddWithValue("elegido", (object?)pedido.RestauranteElegidoId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("asignado", (object?)resultado.RestauranteId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("estado", resultado.Estado.ToString());
            cmd.Parameters.AddWithValue("tiempo", resultado.TiempoEstimado);
            cmd.Parameters.AddWithValue("motivo", resultado.Motivo);

            var idGenerado = cmd.ExecuteScalar();
            if (idGenerado != null && idGenerado != DBNull.Value)
            {
                resultado.PedidoId = Convert.ToInt32(idGenerado);
            }
        }

        if (resultado.Estado == EstadoPedido.Asignado && resultado.RestauranteId.HasValue)
        {
            // Reserva atómica de cupo: PostgreSQL bloquea la fila del restaurante hasta el Commit/Rollback
            using var cmdUpd = new NpgsqlCommand(@"
                UPDATE restaurantes
                SET pedidos_activos = pedidos_activos + 1
                WHERE id = @id
                  AND disponible = TRUE
                  AND pedidos_activos < capacidad_maxima", conn, tx);
            cmdUpd.Parameters.AddWithValue("id", resultado.RestauranteId.Value);
            int filasCupo = cmdUpd.ExecuteNonQuery();

            if (filasCupo == 0)
            {
                const string motivoEspera = "El cupo se ocupó mientras se confirmaba: pedido en cola de espera";
                using var cmdEspera = new NpgsqlCommand(@"
                    UPDATE pedidos
                    SET estado = 'EnEspera',
                        restaurante_asignado_id = NULL,
                        motivo = @motivo
                    WHERE id = @pedidoId", conn, tx);
                cmdEspera.Parameters.AddWithValue("motivo", motivoEspera);
                cmdEspera.Parameters.AddWithValue("pedidoId", resultado.PedidoId);
                cmdEspera.ExecuteNonQuery();

                resultado.Estado = EstadoPedido.EnEspera;
                resultado.RestauranteId = null;
                resultado.RestauranteNombre = "-";
                resultado.Motivo = motivoEspera;
            }
        }

        tx.Commit();
    }

    public List<Pedido> ObtenerPedidosEnEsperaFifo()
    {
        var enEspera = new List<Pedido>();

        using var conn = new NpgsqlConnection(_postgresConn);
        conn.Open();

        using var cmd = new NpgsqlCommand(@"
            SELECT id, producto, restaurante_elegido_id
            FROM pedidos
            WHERE LOWER(estado) = 'enespera'
            ORDER BY id ASC", conn);

        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            enEspera.Add(new Pedido
            {
                Id = reader.GetInt32(0),
                Producto = reader.IsDBNull(1) ? "" : reader.GetString(1),
                RestauranteElegidoId = reader.IsDBNull(2) ? null : reader.GetInt32(2)
            });
        }

        return enEspera;
    }

    public bool ActualizarPedidoEnEsperaEnDb(Resultado resultado)
    {
        using var conn = new NpgsqlConnection(_postgresConn);
        conn.Open();
        using var tx = conn.BeginTransaction();

        // 1. Reserva condicional del cupo antes de promover el pedido
        if (resultado.Estado == EstadoPedido.Asignado)
        {
            if (!resultado.RestauranteId.HasValue)
            {
                tx.Rollback();
                return false;
            }

            using var cmdRest = new NpgsqlCommand(@"
                UPDATE restaurantes
                SET pedidos_activos = pedidos_activos + 1
                WHERE id = @id
                  AND disponible = TRUE
                  AND pedidos_activos < capacidad_maxima", conn, tx);
            cmdRest.Parameters.AddWithValue("id", resultado.RestauranteId.Value);
            if (cmdRest.ExecuteNonQuery() == 0)
            {
                tx.Rollback();
                return false;
            }
        }

        // 2. Promueve el pedido solo si sigue en espera; si ya fue procesado, revierte el cupo reservado
        int filas;
        using (var cmd = new NpgsqlCommand(@"
            UPDATE pedidos
            SET restaurante_asignado_id = @asignado,
                estado = @estado,
                tiempo_estimado = @tiempo,
                motivo = @motivo
            WHERE id = @id
              AND LOWER(estado) = 'enespera'", conn, tx))
        {
            cmd.Parameters.AddWithValue("asignado", (object?)resultado.RestauranteId ?? DBNull.Value);
            cmd.Parameters.AddWithValue("estado", resultado.Estado.ToString());
            cmd.Parameters.AddWithValue("tiempo", resultado.TiempoEstimado);
            cmd.Parameters.AddWithValue("motivo", resultado.Motivo);
            cmd.Parameters.AddWithValue("id", resultado.PedidoId);
            filas = cmd.ExecuteNonQuery();
        }

        if (filas == 0)
        {
            tx.Rollback();
            return false;
        }

        tx.Commit();
        return true;
    }

    /// <summary>
    /// Lee desde PostgreSQL el resumen de pedidos por restaurante y métricas agregadas tras una demo real.
    /// </summary>
    public ResumenDemoDb ObtenerResumenDemoEnDb()
    {
        var restaurantes = new List<(int Id, string Nombre, bool Disponible, int Cap, int Activos)>();
        var asignadosPorRest = new Dictionary<int, int>();
        var esperaPorRest = new Dictionary<int, int>();

        int totalAsignados = 0;
        int totalEnEspera = 0;
        int totalEnEsperaSinRest = 0;
        int totalSinOpciones = 0;
        double tiempoPromedio = 0;

        using var conn = new NpgsqlConnection(_postgresConn);
        conn.Open();

        using (var cmdR = new NpgsqlCommand(
            "SELECT id, nombre, disponible, capacidad_maxima, pedidos_activos FROM restaurantes ORDER BY id", conn))
        using (var rd = cmdR.ExecuteReader())
        {
            while (rd.Read())
            {
                restaurantes.Add((
                    rd.GetInt32(0),
                    rd.GetString(1),
                    rd.GetBoolean(2),
                    rd.GetInt32(3),
                    rd.GetInt32(4)
                ));
            }
        }

        // Conteo de pedidos por restaurante y estado
        using (var cmdP = new NpgsqlCommand(@"
            SELECT COALESCE(restaurante_asignado_id, restaurante_elegido_id, 0) AS rest_id,
                   LOWER(estado) AS est,
                   COUNT(*) AS cant
            FROM pedidos
            GROUP BY 1, 2", conn))
        using (var rd = cmdP.ExecuteReader())
        {
            while (rd.Read())
            {
                int restId = rd.GetInt32(0);
                string est = rd.GetString(1);
                int cant = Convert.ToInt32(rd.GetInt64(2));

                if (est == "asignado")
                {
                    totalAsignados += cant;
                    if (restId > 0) asignadosPorRest[restId] = asignadosPorRest.GetValueOrDefault(restId) + cant;
                }
                else if (est == "enespera")
                {
                    totalEnEspera += cant;
                    if (restId > 0) esperaPorRest[restId] = esperaPorRest.GetValueOrDefault(restId) + cant;
                    else totalEnEsperaSinRest += cant;
                }
                else if (est == "sinopciones")
                {
                    totalSinOpciones += cant;
                }
            }
        }

        // Tiempo estimado promedio sobre pedidos asignados
        using (var cmdAvg = new NpgsqlCommand(
            "SELECT COALESCE(AVG(tiempo_estimado), 0) FROM pedidos WHERE LOWER(estado) = 'asignado'", conn))
        {
            var val = cmdAvg.ExecuteScalar();
            if (val != null && val != DBNull.Value)
                tiempoPromedio = Convert.ToDouble(val);
        }

        var detalle = restaurantes.Select(r => new ResumenRestauranteDemo(
            RestauranteId: r.Id,
            Nombre: r.Nombre,
            CapacidadMaxima: r.Cap,
            PedidosActivos: r.Activos,
            PedidosAsignados: asignadosPorRest.GetValueOrDefault(r.Id),
            PedidosEnEspera: esperaPorRest.GetValueOrDefault(r.Id)
        )).ToList();

        // Desviación estándar de la ocupación (%) entre restaurantes abiertos con capacidad > 0
        var ocupaciones = restaurantes
            .Where(r => r.Disponible && r.Cap > 0)
            .Select(r => (double)r.Activos / r.Cap * 100.0)
            .ToList();

        double desvOcupacion = 0;
        if (ocupaciones.Count > 0)
        {
            double media = ocupaciones.Average();
            desvOcupacion = Math.Sqrt(ocupaciones.Average(o => (o - media) * (o - media)));
        }

        return new ResumenDemoDb(
            PorRestaurante: detalle,
            TotalAsignados: totalAsignados,
            TotalEnEspera: totalEnEspera,
            TotalEnEsperaSinRestaurante: totalEnEsperaSinRest,
            TotalSinOpciones: totalSinOpciones,
            TiempoEstimadoPromedioMin: tiempoPromedio,
            DesviacionOcupacionPct: desvOcupacion
        );
    }

    /// <summary>
    /// Limpia la tabla de pedidos y restablece pedidos_activos = 0 para pruebas controladas.
    /// </summary>
    public void ReiniciarEntornoPruebasEnDb()
    {
        using var conn = new NpgsqlConnection(_postgresConn);
        conn.Open();
        using var tx = conn.BeginTransaction();

        using (var cmdDel = new NpgsqlCommand("DELETE FROM pedidos", conn, tx))
            cmdDel.ExecuteNonQuery();

        using (var cmdReset = new NpgsqlCommand("UPDATE restaurantes SET pedidos_activos = 0", conn, tx))
            cmdReset.ExecuteNonQuery();

        tx.Commit();
    }
}