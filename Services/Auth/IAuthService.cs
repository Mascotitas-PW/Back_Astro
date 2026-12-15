namespace back.Services.Auth;

public interface IAuthService
{
    Task<string> RegistrarAsync(string nombre, string email, string password);
    Task<string> VerificarCorreoAsync(string email, string codigo);
    Task<string> ReenviarCodigoVerificacionAsync(string email);
    Task<string> SolicitarRecuperacionAsync(string email);
    Task<string> RestablecerPasswordAsync(string email, string codigo, string nuevaPassword);
    Task<AuthPayload> LoginAsync(string email, string password);

    Task<AuthPayload> LoginGoogleAsync(string idToken);
}
