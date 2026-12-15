using HotChocolate;
namespace back.Models;

public class User
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    [GraphQLIgnore]
    public string Password { get; set; } = "";
    public string email { get; set; } = string.Empty;
    public string Rol { get; set; } = string.Empty;
    [GraphQLIgnore]
    public bool EmailVerificado { get; set; } = true;
    [GraphQLIgnore]
    public string? CodigoVerificacionHash { get; set; }
    [GraphQLIgnore]
    public DateTime? CodigoVerificacionExpiraUtc { get; set; }
    [GraphQLIgnore]
    public DateTime? CodigoVerificacionEnviadoUtc { get; set; }
    [GraphQLIgnore]
    public int IntentosCodigoVerificacion { get; set; }
}
