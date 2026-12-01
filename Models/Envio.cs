namespace back.Models;

public static class Envio
{
    // Envío gratis si el subtotal de productos es mayor a $500 MXN;
    // de lo contrario se cobra la tarifa real cotizada con Skydropx.
    // Misma regla que muestra el front (useCartStore.js).
    public const decimal UmbralEnvioGratis = 500m;

    public static decimal Aplicar(decimal subtotal, decimal tarifaImporte) =>
        subtotal > UmbralEnvioGratis ? 0m : tarifaImporte;
}
