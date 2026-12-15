namespace back.Services.Auth;

public interface IAuthService
{
    Task<string> RegistrarAsync(string nombre, string email, string password);
    Task<string> VerificarCorreoAsync(string email, string codigo);
    Task<string> ReenviarCodigoVerificacionAsync(string email);
    Task<AuthPayload> LoginAsync(string email, string password);

    Task<AuthPayload> LoginGoogleAsync(string idToken);
}
