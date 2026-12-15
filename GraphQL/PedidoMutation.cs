using System.Security.Claims;
using back.Models;
using back.Payments;
using back.Services;
using back.Services.Actividad;
using back.Services.Auth;
using back.Services.Pedidos;
using HotChocolate;
using HotChocolate.Authorization;
using HotChocolate.Types;
using Microsoft.EntityFrameworkCore;

namespace back.GraphQL;

// Producto y cantidad solicitada
[GraphQLName("ItemPedidoInput")]
public record ItemPedidoInput(
    int ProductoId,
    int Cantidad
);

// Pedido con pago mediante Mercado Pago
[GraphQLName("CrearPedidoInput")]
public record CrearPedidoInput(
    int UsuarioId,
    List<ItemPedidoInput> Items,
    long PaymentId,
    string NombreCompleto,
    string DireccionEntrega,
    string Telefono,
    double? Latitud,
    double? Longitud,
    Guid? CotizacionEnvioId,
    string? RateId,
    string? CodigoPostal,
    string? Estado,
    string? Ciudad,
    string? Colonia
);

// Pedido con pago fuera de línea
[GraphQLName("CrearPedidoSinPagoInput")]
public record CrearPedidoSinPagoInput(
    int UsuarioId,
    List<ItemPedidoInput> Items,
    string MetodoPago,
    string NombreCompleto,
    string DireccionEntrega,
    string Telefono,
    double? Latitud,
    double? Longitud,
    Guid? CotizacionEnvioId,
    string? RateId,
    string? CodigoPostal,
    string? Estado,
    string? Ciudad,
    string? Colonia
);

[ExtendObjectType(typeof(Mutation))]
public class PedidoMutation
{
    private static readonly string[] MetodosSinPago = { "Efectivo" };

    // CREAR PEDIDO CON MERCADO PAGO
    [Authorize]
    public async Task<Pedido> CrearPedido(
        CrearPedidoInput input,
        ClaimsPrincipal user,
        [Service] MercadoPagoPaymentService payments)
    {
        PedidoAuth.ValidarPropietario(user, input.UsuarioId);

        try
        {
            return await payments.CrearPedidoPagadoAsync(
                input.UsuarioId,
                input.PaymentId,
                input.Items,
                input.NombreCompleto,
                input.DireccionEntrega,
                input.Telefono,
                input.Latitud,
                input.Longitud,
                input.CotizacionEnvioId,
                input.RateId,
                input.CodigoPostal,
                input.Estado,
                input.Ciudad,
                input.Colonia);
        }
        catch (PaymentRequestException ex)
        {
            // GraphQLException sí muestra el mensaje al cliente
            throw new GraphQLException(ex.Message);
        }
    }

    // CREAR PEDIDO SIN PAGO EN LÍNEA (efectivo / transferencia)
    [Authorize]
    public async Task<Pedido> CrearPedidoSinPago(
        CrearPedidoSinPagoInput input,
        ClaimsPrincipal user,
        [Service] PedidoService pedidos)
    {
        PedidoAuth.ValidarPropietario(user, input.UsuarioId);

        var metodoPago = (input.MetodoPago ?? "").Trim();
        if (!MetodosSinPago.Contains(metodoPago, StringComparer.OrdinalIgnoreCase))
            throw new GraphQLException("Método de pago no válido para este tipo de pedido.");

        try
        {
            return await pedidos.CrearAsync(new NuevoPedido(
                input.UsuarioId,
                input.Items,
                input.NombreCompleto,
                input.DireccionEntrega,
                input.Telefono,
                $"Pendiente de pago ({metodoPago})",
                input.Latitud,
                input.Longitud,
                input.CotizacionEnvioId,
                input.RateId,
                input.CodigoPostal,
                input.Estado,
                input.Ciudad,
                input.Colonia));
        }
        catch (PaymentRequestException ex)
        {
            throw new GraphQLException(ex.Message);
        }
    }

    // El front llama a actualizarStatusPedido(pedidoId, status)
    private static readonly string[] EstadosValidos = { "Pendiente", "Enviado", "Entregado" };

    [Authorize(Roles = new[] { "Admin" })]
    public async Task<Pedido> ActualizarStatusPedido(
        int pedidoId,
        string status,
        ClaimsPrincipal user,
        [Service] AppDbContext ctx,
        [Service] IActividadService actividad,
        [Service] NotificacionPedidoService notificacionPedido)
    {
        status = (status ?? "").Trim();
        var p = await ctx.Pedidos.FirstOrDefaultAsync(x => x.Id == pedidoId)
            ?? throw new GraphQLException("El pedido no existe.");

        // Se aceptan los estados fijos o los que ya contienen un estado de pago ("Pagado (PayPal)"...)
        if (!EstadosValidos.Contains(status, StringComparer.OrdinalIgnoreCase) && status.Length is < 3 or > 60)
            throw new GraphQLException("Estatus no válido.");

        var anterior = p.Status;
        p.Status = status;
        await ctx.SaveChangesAsync();
        await notificacionPedido.NotificarEstadoAsync(p);
        await actividad.RegistrarAsync("status_cambiado", AuthHelper.ObtenerUsuarioId(user),
            $"Pedido {p.Id}: '{anterior}' → '{status}'");
        return p;
    }
}
