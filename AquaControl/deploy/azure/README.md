# AquaControl en la VM de pruebas

Despliegue aislado en Docker para Ubuntu x64: ASP.NET Core 10, SQL Server 2022 Developer y TLS mediante el proxy Caddy existente. Developer se utiliza únicamente para el piloto de desarrollo y pruebas; no habilita una operación de producción con esa licencia.

El servidor usa `/opt/aquacontrol`. Las credenciales SQL se generan en la VM bajo `shared/secrets`, con permisos privados; no se incluyen en Git, paquetes ni mensajes. La aplicación usa un login restringido a su BD, no la cuenta `sa`. Los puertos 8080 y 1433 no se publican en el host. La red interna de SQL está separada de las otras aplicaciones.

Cada entrega contiene `app/` publicado para linux-x64, `source/`, `sig/` con los originales y Dockerfile.runtime. `AQUA_RELEASE`, `AQUA_IMAGE` y `AQUA_HOST` seleccionan la entrega. Las fotos, claves de sesión y base de datos se conservan fuera del directorio de versión.

El proxy Caddy se conecta a la red `aquacontrol_edge` con IP 172.30.60.2. Solo esa dirección puede reenviar el protocolo HTTPS y la IP del cliente. El contenedor web usa 172.30.60.10. Antes de añadir la red debe comprobarse que 172.30.60.0/24 no se solape con rutas existentes. La configuración del proxy y su Compose se respaldan antes de añadir el nuevo sitio y se valida Caddy antes de recargarlo.

Si el Caddyfile se reemplazó desde el host, el montaje de archivo del contenedor puede conservar un inode anterior. `reload-proxy.sh` copia y valida una instantánea de la configuración actual antes de recargarla. No reinicia el proxy ni los otros servicios. El archivo persistente del host conserva ambos sitios para una futura recreación del contenedor.

La dirección de este piloto es `https://aquacontrol.20-25-26-113.sslip.io/`. El 22 de noviembre de 2026 se verificaron certificado válido, HTTP 200, login y logout con la cuenta existente, cookie de sesión Secure, rechazo 401 de datos administrativos sin sesión, cuatro capas SIG y consulta SQL del dashboard. La base se restauró previamente desde el respaldo verificado y se compararon las 70 tablas de la instancia con el origen. No se ha certificado todavía la APK en un recorrido real.

Para preparar binarios desde el código fuente:

```powershell
dotnet publish src/AquaControl.API -c Release -r linux-x64 --self-contained false -o .local/azure-deploy/app
```

Antes de trasladar datos, generar un respaldo COPY_ONLY con CHECKSUM y VERIFYONLY. Restaurarlo en el SQL Server aislado sin sobrescribir una base existente, comprobar CHECKDB y comparar conteos de todas las tablas. Copiar además las evidencias: el respaldo SQL no contiene archivos de fotografías. No ejecutar `--init` ni semillas de demostración sobre la base restaurada.

La aplicación requiere acceso al SQL restaurado y un nombre HTTPS válido en AllowedHosts. Las pruebas de arranque, sesión, permisos, cartografía y archivos se realizan a través de HTTPS. La validación de GPS, cámara y recorrido en dispositivo físico sigue siendo una prueba de aceptación independiente.

## Descarga de Android en el login

Antes de construir la imagen, copiar la APK firmada a `app/wwwroot/downloads/AquaControl-v0.4.apk` en el directorio de publicación. El enlace del login apunta a esa ruta y la API sirve `.apk` con `application/vnd.android.package-archive`. No se requiere sesión para descargarla. La APK se genera por separado con el proyecto Android; no se guarda una clave de firma ni un binario dentro de este repositorio.

En el piloto se publicó `AquaControl Local 0.4`, de 5.288.997 bytes, para Android 8 o superior. En su login se configura la dirección HTTPS del servidor; la dirección IP privada de un equipo local no corresponde a esta VM.

## Entorno de presentación

`https://demo-aquacontrol.20-25-26-113.sslip.io/` usa `AquaControlDemo`, su propio login SQL y carpetas separadas de evidencias y claves de sesión. Activa `Presentation__Demo=true`, tiene `AllowedHosts` restringido a su nombre y una dirección interna distinta, 172.30.60.11, con alias `aquacontrol-demo`. Caddy reenvía ese nombre al alias, puerto 8080. No usar el alias del principal en ambos servicios.

Consultar `tools/Presentation/README.md` para preparar el escenario ficticio de forma explícita y `docs/16_Presentacion_Azure.md` para la demostración. La herramienta no debe ejecutarse al arrancar la API ni reutilizar una base operativa como demostración.

El respaldo de migración y las claves se mantienen privados. Queda pendiente programar respaldos externos y ensayar su restauración. El rollback de aplicación conserva la base y archivos vigentes; no aplicar un respaldo antiguo sobre nuevas operaciones sin conciliación. La dirección temporal depende de la IP pública de la VM y del servicio DNS elegido.
