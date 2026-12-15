using HotChocolate;
using back.Services.Auth;

namespace back.GraphQL;

public class Mutation
{
    public Task<string> Registrar(
    string nombre,
    string email,
    string password,
    string? rol,
    [Service] IAuthService auth)
    {
        return auth.RegistrarAsync(nombre, email, password);
    }

    public Task<string> VerificarCorreo(
        string email,
        string codigo,
        [Service] IAuthService auth)
    {
        return auth.VerificarCorreoAsync(email, codigo);
    }

    public Task<string> ReenviarCodigoVerificacion(
        string email,
        [Service] IAuthService auth)
    {
        return auth.ReenviarCodigoVerificacionAsync(email);
    }


    public Task<string> SolicitarRecuperacion(
        string email,
        [Service] IAuthService auth)
    {
        return auth.SolicitarRecuperacionAsync(email);
    }

    public Task<string> RestablecerPassword(
        string email,
        string codigo,
        string nuevaPassword,
        [Service] IAuthService auth)
    {
        return auth.RestablecerPasswordAsync(email, codigo, nuevaPassword);
    }

    public Task<AuthPayload> Login(
        string email,
        string password,
        [Service] IAuthService auth)
    {
        return auth.LoginAsync(email, password);
    }

    public Task<AuthPayload> LoginGoogle(
    string idToken,
    [Service] IAuthService auth)
    {
        return auth.LoginGoogleAsync(idToken);
    }
}
