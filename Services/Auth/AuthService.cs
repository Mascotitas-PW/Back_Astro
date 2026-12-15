using back.Models;
using HotChocolate;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace back.Services.Auth;

public class AuthService(
    AppDbContext context,
    IJwtService jwt,
    IConfiguration configuration,
    IEmailSender emailSender,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<string> RegistrarAsync(string nombre, string email, string password)
    {
        nombre = (nombre ?? "").Trim();
        email = (email ?? "").Trim().ToLowerInvariant();


        if (nombre.Length < 2)
            throw new GraphQLException("Escribe tu nombre.");

        if (!EsCorreoValido(email))
            throw new GraphQLException("El correo no es válido.");

        if ((password ?? "").Length < 6)
            throw new GraphQLException("La contraseña debe tener al menos 6 caracteres.");

        if (await context.Usuarios.AnyAsync(u => u.email == email))
            throw new GraphQLException("Ya existe una cuenta con ese correo.");

        var codigo = GenerarCodigo();
        var usuario = new User
        {
            Nombre = nombre,
            email = email,
            Password = BCrypt.Net.BCrypt.HashPassword(password),
            EmailVerificado = false,
            CodigoVerificacionHash = HashCodigo(email, codigo),
            CodigoVerificacionExpiraUtc = DateTime.UtcNow.AddMinutes(10),
            // Siempre Cliente: el rol enviado por el cliente se ignora.
            Rol = "Cliente"
        };

        context.Usuarios.Add(usuario);
        await context.SaveChangesAsync();
        try
        {
            await emailSender.EnviarAsync(
                email,
                "Confirma tu correo de Mascotitas",
                $"<p>Hola {HtmlEncoder.Default.Encode(nombre)},</p><p>Tu código para confirmar el correo es:</p><p style=\"font-size:28px;font-weight:bold;letter-spacing:4px\">{codigo}</p><p>El código vence en 10 minutos.</p>");
        }
        catch (Exception ex)
        {
            context.Usuarios.Remove(usuario);
            await context.SaveChangesAsync();
            logger.LogError(ex, "No se pudo enviar el correo de verificación a {Email}.", email);
            throw new GraphQLException(
                "No se pudo enviar el correo de verificación. Revisa la configuración de Resend o intenta más tarde.");
        }
        usuario.CodigoVerificacionEnviadoUtc = DateTime.UtcNow;
        await context.SaveChangesAsync();
        return "Cuenta creada. Revisa tu correo e ingresa el código de verificación.";
    }

    public async Task<string> VerificarCorreoAsync(string email, string codigo)
    {
        email = NormalizarCorreo(email);
        var usuario = await context.Usuarios.FirstOrDefaultAsync(u => u.email == email);
        if (usuario is null || usuario.EmailVerificado)
            throw new GraphQLException("El código no es válido o ya venció.");

        if (usuario.IntentosCodigoVerificacion >= 5 ||
            usuario.CodigoVerificacionExpiraUtc <= DateTime.UtcNow ||
            usuario.CodigoVerificacionHash is null)
            throw new GraphQLException("El código no es válido o ya venció. Solicita uno nuevo.");

        usuario.IntentosCodigoVerificacion++;
        if (!CodigoCoincide(usuario.email, codigo, usuario.CodigoVerificacionHash))
        {
            await context.SaveChangesAsync();
            throw new GraphQLException("El código no es válido o ya venció.");
        }

        usuario.EmailVerificado = true;
        usuario.CodigoVerificacionHash = null;
        usuario.CodigoVerificacionExpiraUtc = null;
        usuario.CodigoVerificacionEnviadoUtc = null;
        usuario.IntentosCodigoVerificacion = 0;
        await context.SaveChangesAsync();
        return "Correo verificado. Ya puedes iniciar sesión.";
    }

    public async Task<string> ReenviarCodigoVerificacionAsync(string email)
    {
        email = NormalizarCorreo(email);
        var usuario = await context.Usuarios.FirstOrDefaultAsync(u => u.email == email);
        if (usuario is null || usuario.EmailVerificado)
            return "Si la cuenta existe y necesita verificación, enviaremos un código.";

        var ahora = DateTime.UtcNow;
        if (usuario.CodigoVerificacionEnviadoUtc is DateTime enviado && ahora - enviado < TimeSpan.FromMinutes(1))
            return "Si la cuenta existe y necesita verificación, enviaremos un código.";

        var codigo = GenerarCodigo();
        usuario.CodigoVerificacionHash = HashCodigo(email, codigo);
        usuario.CodigoVerificacionExpiraUtc = ahora.AddMinutes(10);
        usuario.IntentosCodigoVerificacion = 0;
        await context.SaveChangesAsync();
        await emailSender.EnviarAsync(
            email,
            "Tu nuevo código de Mascotitas",
            $"<p>Hola {HtmlEncoder.Default.Encode(usuario.Nombre)},</p><p>Tu nuevo código es:</p><p style=\"font-size:28px;font-weight:bold;letter-spacing:4px\">{codigo}</p><p>El código vence en 10 minutos.</p>");
        usuario.CodigoVerificacionEnviadoUtc = DateTime.UtcNow;
        await context.SaveChangesAsync();
        return "Si la cuenta existe y necesita verificación, enviaremos un código.";
    }

    // La recuperación reutiliza las columnas del código de verificación.
    // El prefijo en el hash impide usar un código para la otra operación.
    public async Task<string> SolicitarRecuperacionAsync(string email)
    {
        // Misma respuesta exista o no la cuenta
        const string respuesta = "Si la cuenta existe, enviaremos un código.";
        email = NormalizarCorreo(email);
        var usuario = await context.Usuarios.FirstOrDefaultAsync(u => u.email == email);
        if (usuario is null)
            return respuesta;

        var ahora = DateTime.UtcNow;
        if (usuario.CodigoVerificacionEnviadoUtc is DateTime enviado && ahora - enviado < TimeSpan.FromMinutes(1))
            return respuesta;

        var codigo = GenerarCodigo();
        usuario.CodigoVerificacionHash = HashCodigo($"reset:{email}", codigo);
        usuario.CodigoVerificacionExpiraUtc = ahora.AddMinutes(10);
        usuario.CodigoVerificacionEnviadoUtc = ahora;
        usuario.IntentosCodigoVerificacion = 0;
        await context.SaveChangesAsync();
        try
        {
            await emailSender.EnviarAsync(
                email,
                "Recupera tu contraseña de Mascotitas",
                $"<p>Hola {HtmlEncoder.Default.Encode(usuario.Nombre)},</p><p>Tu código para cambiar la contraseña es:</p><p style=\"font-size:28px;font-weight:bold;letter-spacing:4px\">{codigo}</p><p>Vence en 10 minutos. Si no lo pediste, ignora este correo.</p>");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de recuperación a {Email}.", email);
        }
        return respuesta;
    }

    public async Task<string> RestablecerPasswordAsync(string email, string codigo, string nuevaPassword)
    {
        if ((nuevaPassword ?? "").Length < 6)
            throw new GraphQLException("La contraseña debe tener al menos 6 caracteres.");

        email = NormalizarCorreo(email);
        var usuario = await context.Usuarios.FirstOrDefaultAsync(u => u.email == email);
        if (usuario is null ||
            usuario.CodigoVerificacionHash is null ||
            usuario.CodigoVerificacionExpiraUtc <= DateTime.UtcNow ||
            usuario.IntentosCodigoVerificacion >= 5)
            throw new GraphQLException("El código no es válido o ya venció. Solicita uno nuevo.");

        usuario.IntentosCodigoVerificacion++;
        if (!CodigoCoincide($"reset:{usuario.email}", codigo, usuario.CodigoVerificacionHash))
        {
            await context.SaveChangesAsync();
            throw new GraphQLException("El código no es válido o ya venció.");
        }

        usuario.Password = BCrypt.Net.BCrypt.HashPassword(nuevaPassword);
        usuario.EmailVerificado = true; // demostró que el correo es suyo
        usuario.CodigoVerificacionHash = null;
        usuario.CodigoVerificacionExpiraUtc = null;
        usuario.CodigoVerificacionEnviadoUtc = null;
        usuario.IntentosCodigoVerificacion = 0;
        await context.SaveChangesAsync();
        return "Contraseña actualizada.";
    }

    public async Task<AuthPayload> LoginAsync(string email, string password)
    {
        email = (email ?? "").Trim().ToLowerInvariant();

        var usuario = await context.Usuarios.FirstOrDefaultAsync(u => u.email == email);

        if (usuario is null || !VerificarPassword(usuario, password ?? ""))
            throw new GraphQLException("Correo o contraseña incorrectos.");
        if (!usuario.EmailVerificado)
            throw new GraphQLException("Confirma tu correo antes de iniciar sesión.");

        // Si el usuario se guardó antes con la contraseña en texto plano,
        // se convierte a hash en su primer login correcto.
        if (!usuario.Password.StartsWith("$2"))
        {
            usuario.Password = BCrypt.Net.BCrypt.HashPassword(password);
            await context.SaveChangesAsync();
        }

        return new AuthPayload
        {
            Token = jwt.GenerateToken(usuario),
            Id = usuario.Id,
            Nombre = usuario.Nombre,
            Email = usuario.email,
            Rol = usuario.Rol,
            Usuario = usuario
        };
    }

    private static bool VerificarPassword(User usuario, string password)
    {
        if (string.IsNullOrEmpty(usuario.Password)) return false;

        return usuario.Password.StartsWith("$2")
            ? BCrypt.Net.BCrypt.Verify(password, usuario.Password)
            : usuario.Password == password; // legado: texto plano
    }

    public async Task<AuthPayload> LoginGoogleAsync(string idToken)
    {
        var clientId = configuration["Google:ClientId"]
            ?? throw new InvalidOperationException("Falta Google:ClientId.");

        Google.Apis.Auth.GoogleJsonWebSignature.Payload payload;
        try
        {
            payload = await Google.Apis.Auth.GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new Google.Apis.Auth.GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = new[] { clientId }
                });
        }
        catch (Google.Apis.Auth.InvalidJwtException)
        {
            throw new GraphQLException("El token de Google no es válido.");
        }

        if (!payload.EmailVerified)
            throw new GraphQLException("Tu correo de Google no está verificado.");

        var email = payload.Email.Trim().ToLowerInvariant();
        var usuario = await context.Usuarios.FirstOrDefaultAsync(u => u.email == email);

        if (usuario is null)
        {
            usuario = new User
            {
                Nombre = string.IsNullOrWhiteSpace(payload.Name) ? email.Split('@')[0] : payload.Name,
                email = email,
                Password = "",      // cuenta solo de Google: no entra con contraseña
                Rol = "Cliente",
                EmailVerificado = true
            };
            context.Usuarios.Add(usuario);
            await context.SaveChangesAsync();
        }
        else if (!usuario.EmailVerificado)
        {
            usuario.EmailVerificado = true;
            usuario.CodigoVerificacionHash = null;
            usuario.CodigoVerificacionExpiraUtc = null;
            usuario.CodigoVerificacionEnviadoUtc = null;
            usuario.IntentosCodigoVerificacion = 0;
            await context.SaveChangesAsync();
        }

        return new AuthPayload
        {
            Token = jwt.GenerateToken(usuario),
            Id = usuario.Id,
            Nombre = usuario.Nombre,
            Email = usuario.email,
            Rol = usuario.Rol,
            Usuario = usuario
        };
    }

    private static string NormalizarCorreo(string email) => (email ?? "").Trim().ToLowerInvariant();

    private static bool EsCorreoValido(string email)
    {
        try
        {
            var parsed = new MailAddress(email);
            return string.Equals(parsed.Address, email, StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static string GenerarCodigo() => RandomNumberGenerator.GetInt32(0, 100_000_000).ToString("D8");

    private string HashCodigo(string email, string codigo)
    {
        var key = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Falta Jwt:Key.");
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{email}:{codigo}")));
    }

    private bool CodigoCoincide(string email, string codigo, string hashGuardado)
    {
        try
        {
            var hashIngresado = Convert.FromHexString(HashCodigo(email, (codigo ?? "").Trim()));
            var hashEsperado = Convert.FromHexString(hashGuardado);
            return CryptographicOperations.FixedTimeEquals(hashIngresado, hashEsperado);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
