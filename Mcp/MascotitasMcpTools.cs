using System.ComponentModel;
using back.Services.Actividad;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;

namespace back.Mcp;

// Herramientas MCP (Model Context Protocol) para que un asistente de IA consulte la tienda.
// Se exponen en POST /mcp y solo con JWT de administrador (ver Program.cs).
[McpServerToolType]
public sealed class MascotitasMcpTools
{
    [McpServerTool, Description("Lista el catálogo: id, nombre, precio MXN, stock y categoría. Filtro opcional por nombre de categoría.")]
    public static async Task<object[]> ListarProductos(
        AppDbContext db,
        [Description("Nombre de la categoría (Alimentos, Juguetes, Accesorios...). Opcional.")] string? categoria = null)
    {
        var q = db.Productos.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(categoria))
            q = q.Where(p => p.Categoria != null && p.Categoria.Nombre == categoria);

        return await q.OrderBy(p => p.Nombre)
            .Select(p => (object)new
            {
                p.Id,
                p.Nombre,
                p.Precio,
                p.Stock,
                Categoria = p.Categoria != null ? p.Categoria.Nombre : "Sin categoría"
            })
            .ToArrayAsync();
    }

    [McpServerTool, Description("Productos con stock bajo (por defecto 5 piezas o menos).")]
    public static async Task<object[]> ProductosConStockBajo(
        AppDbContext db,
        [Description("Umbral de stock")] int umbral = 5) =>
        await db.Productos.AsNoTracking()
            .Where(p => p.Stock <= umbral)
            .OrderBy(p => p.Stock)
            .Select(p => (object)new { p.Id, p.Nombre, p.Stock })
            .ToArrayAsync();

    [McpServerTool, Description("Resumen de ventas: total de pedidos, ventas totales y ticket promedio (MXN).")]
    public static async Task<object> ResumenVentas(AppDbContext db)
    {
        var pedidos = await db.Pedidos.CountAsync();
        var total = pedidos == 0 ? 0m : (decimal)await db.Pedidos.SumAsync(p => (double)p.Total);
        return new
        {
            Pedidos = pedidos,
            VentasTotales = decimal.Round(total, 2),
            TicketPromedio = pedidos == 0 ? 0m : decimal.Round(total / pedidos, 2)
        };
    }

    [McpServerTool, Description("Últimos pedidos (id, fecha, estatus, total).")]
    public static async Task<object[]> PedidosRecientes(
        AppDbContext db,
        [Description("Cantidad (1-50)")] int cantidad = 10) =>
        await db.Pedidos.AsNoTracking()
            .OrderByDescending(p => p.Fecha)
            .Take(Math.Clamp(cantidad, 1, 50))
            .Select(p => (object)new { p.Id, p.Fecha, p.Status, p.Total })
            .ToArrayAsync();

    [McpServerTool, Description("Eventos recientes de la bitácora guardada en MongoDB.")]
    public static async Task<List<EventoActividad>> ActividadReciente(
        IActividadService actividad,
        [Description("Cantidad (1-200)")] int cantidad = 20) =>
        await actividad.RecientesAsync(cantidad);
}
