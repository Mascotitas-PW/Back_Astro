using back.Services.Actividad;
using HotChocolate;
using HotChocolate.Authorization;
using HotChocolate.Types;

namespace back.GraphQL;

[ExtendObjectType(typeof(Query))]
public class ActividadQueries
{
    // Últimos eventos guardados en MongoDB (solo administrador)
    [Authorize(Roles = new[] { "Admin" })]
    public Task<List<EventoActividad>> GetActividadReciente(
        int limite,
        [Service] IActividadService actividad) =>
        actividad.RecientesAsync(limite);
}
