using AsignacionPedidos;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace AsignacionPedidos.Web.Services;

public class DocumentoConfiguracion
{
    [BsonId]
    public string Id { get; set; } = "config_global";

    [BsonElement("pesoTiempo")]
    public double PesoTiempo { get; set; } = 0.6;

    [BsonElement("pesoCarga")]
    public double PesoCarga { get; set; } = 0.4;
}

public class RepositorioConfiguracionMongo : IRepositorioConfiguracion
{
    private readonly IMongoCollection<DocumentoConfiguracion> _coleccion;

    public RepositorioConfiguracionMongo(IMongoDatabase database)
    {
        _coleccion = database.GetCollection<DocumentoConfiguracion>("configuracion_metodo");
    }

    public ConfiguracionHeuristica Obtener()
    {
        var doc = _coleccion.Find(c => c.Id == "config_global").FirstOrDefault();
        if (doc == null) return new ConfiguracionHeuristica();

        return new ConfiguracionHeuristica
        {
            PesoTiempo = doc.PesoTiempo,
            PesoCarga = doc.PesoCarga
        };
    }

    public void Guardar(ConfiguracionHeuristica configuracion)
    {
        var doc = new DocumentoConfiguracion
        {
            Id = "config_global",
            PesoTiempo = configuracion.PesoTiempo,
            PesoCarga = configuracion.PesoCarga
        };

        _coleccion.ReplaceOne(
            c => c.Id == "config_global",
            doc,
            new ReplaceOptions { IsUpsert = true }
        );
    }
}