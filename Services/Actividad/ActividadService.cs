using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;

namespace back.Services.Actividad;

// Bitácora de actividad guardada en MongoDB (base NO relacional).
// PostgreSQL guarda lo transaccional (pedidos, stock); MongoDB guarda eventos sin esquema fijo.
public sealed class EventoActividad
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    public string Tipo { get; set; } = string.Empty;      // pedido_creado, status_cambiado...
    public int? UsuarioId { get; set; }
    public string Detalle { get; set; } = string.Empty;
    public DateTime FechaUtc { get; set; } = DateTime.UtcNow;
}

public interface IActividadService
{
    Task RegistrarAsync(string tipo, int? usuarioId, string detalle);
    Task<List<EventoActividad>> RecientesAsync(int limite = 50);
}

public sealed class MongoActividadService : IActividadService
{
    private readonly IMongoCollection<EventoActividad> _coleccion;
    private readonly ILogger<MongoActividadService> _log;

    public MongoActividadService(IConfiguration configuration, ILogger<MongoActividadService> log)
    {
        _log = log;
        var uri = configuration["MONGODB_URI"]
            ?? throw new InvalidOperationException("Falta MONGODB_URI.");
        var db = new MongoClient(uri).GetDatabase(configuration["MongoDb:Database"] ?? "mascotitas");
        _coleccion = db.GetCollection<EventoActividad>("actividad");
    }

    // La bitácora es secundaria: nunca debe romper un pedido.
    public async Task RegistrarAsync(string tipo, int? usuarioId, string detalle)
    {
        try
        {
            await _coleccion.InsertOneAsync(new EventoActividad
            {
                Tipo = tipo,
                UsuarioId = usuarioId,
                Detalle = detalle,
                FechaUtc = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _log.LogWarning(ex, "No se pudo registrar el evento {Tipo} en MongoDB.", tipo);
        }
    }

    public async Task<List<EventoActividad>> RecientesAsync(int limite = 50) =>
        await _coleccion.Find(FilterDefinition<EventoActividad>.Empty)
            .SortByDescending(e => e.FechaUtc)
            .Limit(Math.Clamp(limite, 1, 200))
            .ToListAsync();
}

// Sin MONGODB_URI (pruebas, desarrollo) la app funciona igual, sin bitácora.
public sealed class NullActividadService : IActividadService
{
    public Task RegistrarAsync(string tipo, int? usuarioId, string detalle) => Task.CompletedTask;
    public Task<List<EventoActividad>> RecientesAsync(int limite = 50) => Task.FromResult(new List<EventoActividad>());
}
