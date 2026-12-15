# Mascotitas — Back-end

API de la tienda Mascotitas hecha con **ASP.NET Core**, **GraphQL (Hot Chocolate)** y **PostgreSQL** (Entity Framework Core). Maneja autenticación, catálogo, pedidos, pagos, cotización de envíos, domicilios, facturación CFDI 4.0, bitácora de actividad y un servidor **MCP** para asistentes de IA.

## Tecnologías

|Área|Herramienta|
|---|---|
|Framework|ASP.NET Core, .NET 10 (minimal APIs + GraphQL)|
|GraphQL|Hot Chocolate: queries, mutations, **subscriptions** (WebSocket), filtrado y ordenamiento|
|Base de datos|PostgreSQL con EF Core (Npgsql)|
|Bitácora|MongoDB (colección `actividad`); sin `MONGODB_URI` se usa un servicio nulo y la app sigue funcionando|
|Autenticación|JWT Bearer (HS256), contraseñas con **BCrypt**, inicio con **Google**|
|Pagos|Mercado Pago (tarjeta) y PayPal (Orders v2)|
|Envíos|Skydropx (cotización con tarifas)|
|Facturación|Facturama (timbrado CFDI 4.0)|
|Imágenes|Cloudinary (o disco local si no hay `CLOUDINARY_URL`)|
|Códigos postales|Zippopotam.us + Nominatim (ciudad)|
|IA|Model Context Protocol (MCP) en `/mcp`, solo para Admin|
|Pruebas|xUnit + `WebApplicationFactory` + base en memoria|

## Estructura

```text
back/
├── Program.cs                 Servicios, middleware, endpoints REST y preparación de la BD
├── AppDbContext.cs            DbSets, nombres de tablas y datos semilla
├── GraphQL/
│   ├── Query.cs               catálogo, pedidos, estadísticas
│   ├── Mutation.cs            registrar, login, loginGoogle
│   ├── ProductMutation.cs     CRUD de productos (Admin)
│   ├── PedidoMutation.cs      crearPedido / crearPedidoSinPago / actualizarStatusPedido
│   ├── DomicilioGraphQL.cs    domicilios y aceptación legal
│   ├── FacturaGraphQL.cs      datos fiscales (consulta) y facturas
│   ├── FacturaMutation.cs     guardarDatosFiscales, solicitarFactura, registrarVenta
│   ├── ActividadGraphQL.cs    bitácora reciente (Admin)
│   ├── PedidoAuth.cs          validaciones de propietario
│   └── Subscription.cs        stock, productos y pedidos en vivo
├── Models/                    Pedido, Producto, Factura, Domicilio, CotizacionEnvio, Envio…
├── Payments/
│   ├── MercadoPagoPaymentService.cs, ProcessOrderEndpoint.cs
│   ├── PayPal/                PayPalPaymentService, PayPalEndpoint, modelos
│   ├── SkydropxClient.cs, EnvioEndpoint.cs, CotizacionValidation.cs
│   └── MexicoPostalService.cs
├── Services/
│   ├── Auth/                  AuthService, JwtService, AuthHelper
│   ├── Pedidos/PedidoService.cs   ÚNICO lugar donde se crea un pedido
│   ├── Factura/FacturacionService.cs   XML/HTML CFDI + timbrado
│   ├── Actividad/             Bitácora en MongoDB (o servicio nulo)
│   └── Producto/              CloudinaryImageService / ImageService
├── Mcp/MascotitasMcpTools.cs  Herramientas MCP para asistentes de IA
├── Http/ApiErrorHandling.cs   Manejo global de errores (500 genérico con CORS)
├── Migrations/                Migraciones de EF Core
├── Dockerfile                 Imagen para despliegue en contenedor
└── Tests/                     Pruebas de envíos, Skydropx, postal y Mercado Pago
```

## Instalación

Requisitos: **.NET 10 SDK**, **PostgreSQL** accesible y, para los pagos/envíos, cuentas de prueba de cada proveedor.

```bash
cd back
dotnet restore
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "<mínimo 32 caracteres>"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=mascotitas;Username=postgres;Password=<clave>"
dotnet run
```

GraphQL queda en `/graphql` (con la herramienta Banana Cake Pop en desarrollo). Al arrancar, el servidor crea las tablas y columnas faltantes (`CREATE/ALTER … IF NOT EXISTS`) y aplica los datos semilla, así que basta con tener la base de datos vacía para empezar.

## Configuración

Se lee de *user-secrets*, `appsettings` o variables de entorno (en Render/Linux se usa `__` en lugar de `:`, por ejemplo `Jwt__Key`).

|Clave|Obligatoria|Descripción|
|---|---|---|
|`ConnectionStrings:DefaultConnection`|Sí|Cadena de PostgreSQL|
|`Jwt:Key`|Sí|Clave de firma (32+ caracteres)|
|`Jwt:Issuer` / `Jwt:Audience`|No|Por defecto `mascotitas`|
|`Jwt:ExpireHours`|No|Duración del token en horas (por defecto 8)|
|`Google:ClientId`|Para Google|ID de cliente de Google|
|`Email:ResendApiKey`|Para registro por correo|Clave secreta de la API de Resend|
|`Email:From`|Para registro por correo|Remitente verificado, por ejemplo `Mascotitas <no-reply@tudominio.com>`|
|`MP_TOKEN`|Para tarjeta|Access token de Mercado Pago|
|`MERCADOPAGO_CURRENCY`|No|Por defecto `MXN`|
|`PAYPAL_CLIENT_ID`, `PAYPAL_CLIENT_SECRET`|Para PayPal|Credenciales de la app|
|`PayPal:BaseUrl`, `PayPal:Currency`|No|Sandbox y `MXN` por defecto|
|`Skydropx:BaseUrl`, `Skydropx:ClientId`, `Skydropx:ClientSecret`|Para envíos|API de Skydropx|
|`Skydropx:Origin:*`|Para envíos|Dirección de origen (código postal, estado, ciudad, colonia)|
|`Skydropx:Parcel:LengthCm` `WidthCm` `HeightCm`|Para envíos|Medidas de la caja (positivas)|
|`Skydropx:Parcel:TareWeightKg`|No|Peso de la caja vacía|
|`Facturama:Usuario`, `Facturama:Password`|Para timbrar|Sin ellas la factura queda como **Borrador**|
|`Facturama:Produccion`|No|`true` para producción; sandbox por defecto|
|`Factura:Emisor:Rfc` `Nombre` `Regimen` `CodigoPostal`|Para facturar|Datos del emisor|
|`MONGODB_URI`|No|Cadena de MongoDB para la bitácora de actividad|
|`MongoDb:Database`|No|Nombre de la base de MongoDB para la bitácora|
|`CLOUDINARY_URL`|No|Si falta, las imágenes se guardan en `uploads/images`|

**CORS** permite `http://localhost:4321` y `https://mascotitas-pw.github.io` (política `AllowReact` en `Program.cs`).

## API

### GraphQL (`/graphql`)

|Tipo|Operaciones|Acceso|
|---|---|---|
|Query|`categorias`, `productos`|Público|
|Query|`pedidos`, `users`, `estadisticas`, `actividadReciente`|Admin|
|Query|`pedidosPorUsuario`, `pedidoPorId`, `detallePedido`|Sesión (propietario o Admin)|
|Query|`misDomicilios`, `terminosAceptados`, `misFacturas`, `misDatosFiscales`|Sesión|
|Query|`catalogoUsosCfdi`, `catalogoRegimenesFiscales`|Público|
|Mutation|`registrar`, `login`, `loginGoogle`|Público|
|Mutation|`verificarCorreo`, `reenviarCodigoVerificacion`|Público (el código vence en 10 minutos)|
|Mutation|`crearProducto`, `actualizarProducto`, `eliminarProducto`|Admin|
|Mutation|`crearPedido` (tarjeta), `crearPedidoSinPago` (efectivo)|Sesión (propietario o Admin)|
|Mutation|`actualizarStatusPedido`, `registrarVenta`|Admin|
|Mutation|`guardarDomicilio`, `eliminarDomicilio`, `aceptarTerminos`|Sesión|
|Mutation|`guardarDatosFiscales`, `solicitarFactura`|Sesión|
|Subscription|`onStockActualizado`, `onProductoCambiado`, `onPedidoCreado`|Público|

El registro **siempre crea clientes**: el parámetro `rol` se ignora. Para crear un administrador se cambia el campo `Rol` a `Admin` directamente en la base de datos.

### REST

|Método y ruta|Acceso|Función|
|---|---|---|
|`POST /process_order`|Sesión|Cobra con Mercado Pago (monto calculado en el servidor)|
|`POST /api/orders`|Sesión|Crea la orden de PayPal|
|`POST /api/orders/{orderId}/capture`|Sesión|Captura el pago y crea el pedido|
|`POST /api/envios/cotizaciones`|Sesión|Cotiza el envío (vigencia 24 h)|
|`GET /api/codigos-postales/{cp}`|Público|Estado, ciudad y colonias|
|`POST /api/imagenes`|Admin|Sube una imagen (JPG/PNG/WEBP, máx. 5 MB, valida la firma del archivo)|
|`GET /api/facturas/{id}/xml` · `/pdf`|Sesión (propietario o Admin)|Descarga de la factura|
|`POST /webhook/mercadopago`|Público|Recibe notificaciones y las registra en el log; responde 200|
|`/mcp`|Admin|Servidor MCP para asistentes de IA (ver abajo)|

### Servidor MCP (`/mcp`)

Expone herramientas de solo consulta, protegidas con JWT de Admin:

- `ListarProductos`: catálogo con id, nombre, precio, stock y categoría; filtro opcional por categoría.
- `ProductosConStockBajo`: productos con stock igual o menor a un umbral (5 por defecto).
- `ResumenVentas`: total de pedidos, ventas totales y ticket promedio.
- `PedidosRecientes`: últimos pedidos (1 a 50).
- `ActividadReciente`: eventos recientes de la bitácora en MongoDB.

## Reglas de negocio importantes

- **El total lo calcula el servidor** con `PedidoService.CalcularTotalAsync`: suma de productos + tarifa de envío elegida + IVA.
- **Envío:** si el subtotal de productos es de **$500 MXN o más**, el envío es gratis (`Envio.Aplicar` en `Models/Envio.cs`). Por debajo de ese monto se cobra la tarifa cotizada con Skydropx. El pedido guarda `CostoEnvio` (tarifa cotizada) y `DescuentoEnvio` (descuento aplicado), y el total cobrado es productos + (`CostoEnvio` − `DescuentoEnvio`) + IVA. La misma regla se aplica en `PedidoService` y en el cobro de Mercado Pago.
- **Verificación antes de guardar:** con Mercado Pago se consulta el pago (estado `approved`, importe, moneda, usuario y productos del `metadata`); con PayPal se valida y captura la orden. Si algo no coincide, **no se crea el pedido**.
- **Transacción:** descuento de stock, pedido y detalle se guardan juntos; si falla, se revierte.
- **Cotización de envío:** debe pertenecer al usuario, no estar vencida y coincidir con el domicilio (CP, estado, ciudad y colonia).
- **Factura:** solo para pedidos con estado "Entregado", una por pedido, IVA 16 % (`TasaOCuota 0.160000`), clave SAT `65210301`. Si hubo envío gratis, el envío aparece por su importe cotizado con el atributo `Descuento` (CFDI 4.0), y el total fiscal coincide con lo cobrado. Facturama recibe el descuento como `Discount` en cada item.
- **Venta interna (serie V):** `registrarVenta` genera un comprobante de control interno con el mismo criterio de envío y descuento. No es CFDI.
- **Errores:** las excepciones de validación llegan al cliente como mensajes legibles; cualquier otra devuelve un 500 genérico sin detalles internos.
- **Correo:** Resend envía códigos de verificación al registrar, y notificaciones cuando se crea un pedido o cambia su estado. El login con contraseña requiere correo verificado; Google usa la validación de email de su token.

## Pruebas

```bash
dotnet test
```

Las pruebas de integración levantan la API con base de datos **en memoria** y dobles de Skydropx y del servicio postal; no se conectan a proveedores reales.

## Despliegue

Pensado para **Render** (servicio web .NET, con el `Dockerfile` incluido) con PostgreSQL. Define las variables de entorno de la tabla de configuración, usa `Jwt__Key` (doble guion bajo) y verifica que el origen del front esté en la política CORS.
