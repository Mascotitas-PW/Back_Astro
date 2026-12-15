using System.Text.Encodings.Web;
using back.Models;
using back.Services.Auth;
using Microsoft.EntityFrameworkCore;

namespace back.Services;

public sealed class NotificacionPedidoService(
    AppDbContext context,
    IEmailSender emailSender,
    ILogger<NotificacionPedidoService> logger)
{
    public async Task NotificarEstadoAsync(Pedido pedido, CancellationToken cancellationToken = default)
    {
        var destinatario = await context.Usuarios
            .Where(usuario => usuario.Id == pedido.UsuarioId && usuario.EmailVerificado)
            .Select(usuario => usuario.email)
            .SingleOrDefaultAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(destinatario)) return;

        var numeroPedido = pedido.NumeroPedidoUsuario > 0
            ? pedido.NumeroPedidoUsuario.ToString()
            : pedido.Id.ToString();
        var estado = HtmlEncoder.Default.Encode(pedido.Status);
        var html = $"<p>Hola {HtmlEncoder.Default.Encode(pedido.NombreCompleto ?? string.Empty)},</p>" +
                   $"<p>El pedido #{numeroPedido} tiene el estado: <strong>{estado}</strong>.</p>" +
                   $"<p>Total: ${pedido.Total:0.00} MXN</p>";

        try
        {
            await emailSender.EnviarAsync(
                destinatario,
                $"Actualización de tu pedido #{numeroPedido}",
                html,
                cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "No se pudo enviar el estado del pedido {PedidoId} por correo.", pedido.Id);
        }
    }
}
