# TiendaCry

Proyecto final de Programación Móvil y Web para un club de beneficios. Los comercios administran sus promociones desde la web. Los socios consultan ofertas, pagan su membresía y generan cupones desde el celular. Los empleados registran canjes de promociones escaneando el QR del socio.

## Aplicaciones publicadas

| Aplicación | Dirección |
| --- | --- |
| Frontend web | [https://tiendacry.runasp.net/](https://tiendacry.runasp.net/) |
| Backend API | [https://tiendacry-backend.runasp.net](https://tiendacry-backend.runasp.net) |

## Estructura del proyecto

| Proyecto | Descripción |
| --- | --- |
| `TiendaCry.Backend` | API en ASP.NET Core, reglas de negocio, repositorios, acceso a PostgreSQL, envío de correos y almacenamiento de imágenes. |
| `TiendaCry.Web` | Frontend en Blazor WebAssembly para la administración de la plataforma y las tiendas. |
| `TiendaCry.Mobile` | Aplicación .NET MAUI Blazor Hybrid para empleados y socios. El desarrollo móvil se centra en Android. |
| `TiendaCry.Shared` | DTOs, modelos de formularios y definiciones de autenticación compartidos. |

## Tecnologías

- C# y .NET 11.
- ASP.NET Core y Entity Framework Core con Npgsql y PostgreSQL.
- Blazor WebAssembly y .NET MAUI Blazor Hybrid.
- MudBlazor para los componentes de interfaz.
- JWT y refresh tokens para la autenticación.
- BCrypt para las contraseñas, MailKit para los correos y Serilog para los logs.

## Funcionalidades implementadas

### Autenticación y cuentas

- Registro, inicio y cierre de sesión en web y móvil.
- Verificación del correo mediante un link y modificación del correo aún no verificado.
- Recuperación de contraseña mediante un link enviado por e-mail.
- Cambio obligatorio de contraseña temporal para cuentas generadas por un administrador.
- Renovación de sesión mediante refresh tokens. Las solicitudes simultáneas de una misma instancia del cliente reutilizan la sesión renovada.
- Perfil móvil de empleados y socios, con cambio de correo confirmado por link y cambio de contraseña con confirmación.

La confirmación de correo y el restablecimiento mediante los links se realizan en la web. En móvil, el usuario vuelve a la aplicación después de completar el proceso.

### Administración de TiendaCry en la web

- Alta, listado y baja de usuarios y administradores.
- Consulta de tiendas, revisión de solicitudes, aprobación, rechazo con motivo y baja.
- Consulta de promociones por tienda, revisión de solicitudes, aprobación, rechazo con motivo y cancelación.
- Detalles de promociones con los datos de la tienda y su dirección.
- Alta, consulta, modificación y eliminación de categorías.
- Consulta del historial de cupones por socio, con código, importe, fechas y estado. Cancelación de cupones activos elegibles.
- Estadísticas por tienda con el historial de promociones aprobadas y el total de canjes registrados.

Los nombres de categorías se comprueban sin distinguir mayúsculas y minúsculas. Una categoría con tiendas asociadas no puede eliminarse.

### Administración de tiendas en la web

- Solicitud de alta y modificación de solicitudes rechazadas para reenviarlas a revisión.
- Gestión de empleados: incorporar una cuenta existente o crear una nueva con contraseña temporal.
- Baja del vínculo de un empleado sin eliminar su cuenta.
- Creación de promociones con imagen y fechas, consulta de detalles, motivo de rechazo y cancelación.
- Contador de canjes por promoción.
- Cancelación de relaciones con TiendaCry.

### Aplicación móvil

- Selector de tiendas para empleados y consulta de las promociones vigentes de la tienda elegida.
- Alta automática como socio para usuarios comunes. Los empleados y administradores de tienda pueden elegir convertirse en socios.
- Listado y detalle de promociones vigentes para socios.
- Selección de provincia y ciudad en el perfil del socio.
- Filtro por provincia, mostrando primero las promociones de la ciudad seleccionada. Si no hay ubicación configurada, se solicita seleccionarla.
- Barras inferiores para navegar dentro de los modos empleado y socio.

Salir del modo empleado vuelve al selector y conserva la sesión. Al salir del modo socio, se vuelve al selector si el usuario también es empleado; en caso contrario, se cierra la sesión. El selector incluye un botón para cerrar la sesión.

### Membresías, promociones y cupones

- **Membresía.** El socio consulta su vigencia y sus beneficios en la app. Para pagar o renovar, abre el checkout de Mercado Pago. El backend verifica el pago notificado por el webhook antes de registrar el período de membresía.
- **Canje de promociones por QR.** El socio con membresía activa muestra un QR temporal. El empleado elige una promoción de su tienda y escanea el código. El backend valida el canje y evita registrar dos usos del mismo QR.
- **Cupones de Tiendanube.** El socio genera cupones de un solo uso con el saldo disponible de su membresía. Puede consultar su estado y cancelar cupones elegibles que todavía no se hayan usado. Si la emisión queda pendiente, puede verificarla desde la app.

## Permisos y bajas

El JWT contiene los roles utilizados por la interfaz. El backend valida los permisos y los vínculos con cada tienda antes de permitir las acciones correspondientes.

Las bajas de usuarios, administradores, tiendas y vínculos conservan los registros y el historial. Al dar de baja a un usuario se revocan sus sesiones y sus vínculos activos. Si administra tiendas, también se dan de baja esas tiendas y sus vínculos, y se cancelan sus promociones aprobadas o pendientes. Las cuentas de los otros empleados se conservan.

## Ejecución local

### Requisitos

- SDK de .NET 11 y `dotnet-ef` compatible con EF Core 11 para aplicar las migraciones.
- PostgreSQL y una base de datos de desarrollo.
- Configuración de JWT y una cuenta SMTP para el envío de correos.
- Para Android, workload `maui-android`, Android SDK y un emulador o dispositivo conectado mediante ADB.

### Configuración del backend

En desarrollo, configurar los valores propios del entorno mediante User Secrets del proyecto `TiendaCry.Backend`. En el servidor, utilizar la configuración del entorno de despliegue.

| Sección | Claves |
| --- | --- |
| Base de datos | `ConnectionStrings:DefaultConnection` |
| JWT | `JwtSettings:Key`, `JwtSettings:Issuer`, `JwtSettings:Audience`, `JwtSettings:ExpiryMinutes` |
| SMTP | `EmailSettings:Host`, `EmailSettings:Port`, `EmailSettings:Username`, `EmailSettings:Password` |
| Remitente | `EmailSettings:FromEmail`, `EmailSettings:FromName` |
| Links de correo | `EmailSettings:UrlVerificacion`, `EmailSettings:UrlRecuperacionContrasena` |
| Mercado Pago | `MercadoPago:AccessToken`, `MercadoPago:WebhookSecret`, `MercadoPago:PrecioMembresia`, `MercadoPago:MontoMensualCupones` |
| Tiendanube | `TiendaNube:IdTienda`, `TiendaNube:AccessToken`, `TiendaNube:UserAgent` |

Para trabajar con el frontend local, las URLs de los links son:

- Verificación y confirmación de cambio de correo: `https://localhost:7264/verificar-email`.
- Recuperación: `https://localhost:7264/restablecer-contrasena`.

Las credenciales y claves privadas no deben incluirse en el repositorio ni en la configuración pública de Blazor WebAssembly.

El flujo de pago completo requiere que Mercado Pago pueda alcanzar `POST /api/mercadopago/webhook` en una URL pública del backend. Las operaciones de emisión y cancelación de cupones requieren una tienda y credenciales válidas de Tiendanube.

Al iniciar el backend se ejecutan los seeders de estados, roles de tienda, categorías, tipos de token de correo y ubicación. Los seeders requieren que el esquema de la base ya exista. La carga inicial de provincias y localidades consulta la API Georef. No se crea automáticamente una cuenta de administrador de TiendaCry: el alta desde la aplicación requiere un administrador existente.

### Backend y web

Con la conexión de desarrollo configurada, aplicar las migraciones desde la raíz de la solución antes del primer arranque.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet ef database update --project TiendaCry.Backend
```

Después, iniciar el backend y la web en dos terminales.

```powershell
dotnet run --project TiendaCry.Backend --launch-profile https
```

```powershell
dotnet run --project TiendaCry.Web --launch-profile https
```

- Backend local: `https://localhost:7283`.
- Frontend local: `https://localhost:7264`.
- Documento OpenAPI en Development: `https://localhost:7283/openapi/v1.json`.

La dirección de la API web se define en `TiendaCry.Web/wwwroot/appsettings.Development.json` y `appsettings.Production.json`, bajo `Apis:TiendaCry`. La URL del backend es configuración pública; las credenciales permanecen en el servidor.

### Android

Con el backend local en ejecución y un dispositivo o emulador conectado, reenviar el puerto por ADB. Desde la raíz de la solución, ejecutar lo siguiente.

```powershell
adb devices
adb reverse tcp:7283 tcp:7283
dotnet build TiendaCry.Mobile/TiendaCry.Mobile.csproj -f net11.0-android -t:Run -c Debug
```

La configuración actual de `MauiProgram.cs` utiliza:

| Configuración | Backend |
| --- | --- |
| Debug | `https://localhost:7283/`, con el puerto reenviado desde Android a la PC mediante `adb reverse`. |
| Release | `https://tiendacry-backend.runasp.net/`. |

Para ejecutar en un dispositivo específico:

```powershell
adb devices
dotnet build TiendaCry.Mobile/TiendaCry.Mobile.csproj -f net11.0-android -t:Run -c Release "-p:AdbTarget=-s ID_DEL_DISPOSITIVO"
```

Reemplazar `ID_DEL_DISPOSITIVO` por el identificador que muestra ADB. Si hay varios dispositivos conectados, usar también `adb -s ID_DEL_DISPOSITIVO reverse tcp:7283 tcp:7283` para configurar el reenvío de Debug en el equipo elegido.

La excepción de certificado configurada en Debug se aplica a `HttpClient`. La carga de imágenes del WebView utiliza su propia validación de certificados.

## Sesiones, imágenes y logs

- La web guarda los tokens en `localStorage`; móvil utiliza `SecureStorage`.
- Los archivos de imágenes se almacenan en `TiendaCry.Backend/wwwroot/uploads/promociones`; la tabla `Imagenes` guarda sus metadatos y su relación con la promoción.
- Los logs se escriben diariamente en `Logs/log-.txt`, relativo al directorio de ejecución del backend.
- Las imágenes subidas y los logs están excluidos del control de versiones. Al desplegar, se debe conservar el almacenamiento de imágenes para que las rutas guardadas sigan funcionando.

## Capturas de pruebas

Capturas tomadas durante las pruebas. Algunas corresponden a versiones anteriores de la interfaz.

### Página web

#### Panel del administrador de TiendaCry

![Panel del administrador de TiendaCry](PruebasImagenes/Web/Administrador.png)

#### Gestión de tiendas

![Gestión de tiendas](PruebasImagenes/Web/AdministradorTiendas.png)

#### Detalles de una tienda

![Detalles de una tienda](PruebasImagenes/Web/AdministradorDetalleTienda.png)

#### Revisión de una promoción pendiente

![Revisión de una promoción pendiente](PruebasImagenes/Web/AdministradorPromocionJuzgar.png)

#### Panel del administrador de tienda

![Panel del administrador de tienda](PruebasImagenes/Web/AdministradorTienda.png)

#### Gestión de promociones de la tienda

![Gestión de promociones de la tienda](PruebasImagenes/Web/AdministradorTiendaPromociones.png)

#### Solicitud de alta de una promoción

![Solicitud de alta de una promoción](PruebasImagenes/Web/AdministradorTiendaAddPromocion.png)

### Aplicación móvil

#### Selección de modo socio o empleado

<img src="PruebasImagenes/Movil/HomePageSocioYEmpleado.jpeg" alt="Selección de modo socio o empleado" width="280">

#### Promociones disponibles para el socio

<img src="PruebasImagenes/Movil/SocioPromociones.jpeg" alt="Promociones disponibles para el socio" width="280">

#### Detalle de una promoción para el socio

<img src="PruebasImagenes/Movil/SocioPromocionDetalle.jpeg" alt="Detalle de una promoción para el socio" width="280">

#### Perfil del socio

<img src="PruebasImagenes/Movil/DetallesCuentaSocio.jpeg" alt="Perfil del socio" width="280">

#### Promociones de la tienda para el empleado

<img src="PruebasImagenes/Movil/EmpleadoPromociones.jpeg" alt="Promociones de la tienda para el empleado" width="280">

#### Promoción seleccionada por el empleado

<img src="PruebasImagenes/Movil/EmpleadoEscanearQR.jpeg" alt="Promoción seleccionada por el empleado" width="280">
