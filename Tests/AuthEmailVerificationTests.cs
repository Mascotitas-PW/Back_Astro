using System.Text.RegularExpressions;
using back.Models;
using back.Services.Auth;
using HotChocolate;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace back.Tests;

public sealed class AuthEmailVerificationTests
{
    [Fact]
    public async Task RegistroRequiereVerificarCorreoAntesDeIniciarSesion()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new AppDbContext(options);
        var emailSender = new CapturingEmailSender();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "test-jwt-key-that-is-long-enough-for-hmac"
            })
            .Build();
        var service = new AuthService(context, new TestJwtService(), configuration, emailSender,
            NullLogger<AuthService>.Instance);

        await service.RegistrarAsync("Cliente", "cliente@example.com", "secreto123");

        var user = await context.Usuarios.SingleAsync();
        Assert.False(user.EmailVerificado);
        await Assert.ThrowsAsync<GraphQLException>(() => service.LoginAsync("cliente@example.com", "secreto123"));

        var codigo = Regex.Match(emailSender.Html!, @"\b\d{8}\b").Value;
        Assert.Equal(8, codigo.Length);
        await service.VerificarCorreoAsync("cliente@example.com", codigo);

        Assert.True(user.EmailVerificado);
        var payload = await service.LoginAsync("cliente@example.com", "secreto123");
        Assert.Equal("test-token", payload.Token);
    }

    [Fact]
    public async Task RegistroQueNoPuedeEnviarCorreoDevuelveErrorSeguroYNoGuardaCuenta()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var context = new AppDbContext(options);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "test-jwt-key-that-is-long-enough-for-hmac"
            })
            .Build();
        var emailSender = new FailingEmailSender();
        var service = new AuthService(context, new TestJwtService(), configuration, emailSender,
            NullLogger<AuthService>.Instance);

        var error = await Assert.ThrowsAsync<GraphQLException>(
            () => service.RegistrarAsync("Cliente", "cliente@example.com", "secreto123"));

        Assert.Equal(
            "No se pudo enviar el correo de verificación. Revisa la configuración de Resend o intenta más tarde.",
            error.Message);
        Assert.Empty(await context.Usuarios.ToListAsync());
    }

    private sealed class CapturingEmailSender : IEmailSender
    {
        public string? Html { get; private set; }

        public Task EnviarAsync(string destinatario, string asunto, string html, CancellationToken cancellationToken = default)
        {
            Html = html;
            return Task.CompletedTask;
        }
    }

    private sealed class FailingEmailSender : IEmailSender
    {
        public Task EnviarAsync(string destinatario, string asunto, string html, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("private-provider-response");
    }

    private sealed class TestJwtService : IJwtService
    {
        public string GenerateToken(User usuario) => "test-token";
    }
}