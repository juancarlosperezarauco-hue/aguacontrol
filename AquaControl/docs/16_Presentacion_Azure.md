# Presentación de AquaControl en Azure

Verificación del 22 de noviembre de 2026. Se dispone de dos entornos independientes sobre la misma VM de pruebas:

| Entorno | Dirección | Uso |
| --- | --- | --- |
| Principal | https://aquacontrol.20-25-26-113.sslip.io/ | Base migrada, conservando padrón y operaciones |
| Demostración | https://demo-aquacontrol.20-25-26-113.sslip.io/ | Clientes, medidores, posiciones y evidencias ficticios |
| APK Android | https://aquacontrol.20-25-26-113.sslip.io/downloads/AquaControl-v0.4.apk | Instalador firmado, descarga pública desde el login |
| Código | https://github.com/juancarlosperezarauco-hue/aguacontrol | Código fuente y documentación |

Las cuentas `presentacion.admin`, `presentacion.supervisor`, `presentacion.lector` y `presentacion.tecnico` corresponden a los cuatro perfiles de demostración. Cada entorno tiene sus propias contraseñas, entregadas por separado en archivos privados. Las cuentas nuevas del principal requieren cambio de contraseña. La cuenta original del dueño se conserva.

## Guion de demostración

1. Abrir el entorno de demostración. La franja inferior identifica expresamente los datos ficticios.
2. Entrar como supervisor. Buscar `DEMO-PRES` en el visor para localizar los servicios. Se prepararon nueve conexiones: la número 08 está pendiente de instalación y se excluye de las lecturas.
3. Consultar la ruta de lectura 1: tiene tres paradas, con una ya completada y dos pendientes. La ruta técnica 4 tiene dos reconexiones pendientes; la orden 8 muestra un mantenimiento asignado.
4. Revisar la orden 1 cerrada: actividades, evidencia simulada, visita y lectura. El consumo de ejemplo es 5 m³ y el recibo es 20 BOB, con tarifa ficticia de cargo fijo 10 más 2 BOB por m³.
5. Revisar las órdenes 4 y 5: corte y reconexión del servicio ficticio 09, verificados y cerrados. Consultar la bitácora y el cambio de estado de la conexión.
6. Descargar la APK desde el login, sin necesidad de sesión. Requiere Android 8 o superior. En su campo servidor ingresar la dirección HTTPS del entorno que se utilizará, sin `#map` ni rutas de módulos. Usar las credenciales de ese mismo entorno.
7. En un recorrido de aceptación con teléfono, registrar ubicación, lectura o trabajo y fotografía auténtica por medidor, y verificar el seguimiento desde el supervisor. Esta prueba física todavía debe realizarse; las posiciones e imágenes precargadas son sintéticas.

Los números anteriores describen el escenario inicial del 22 de noviembre. Las operaciones posteriores pueden modificarlo; no se reinicia automáticamente ni se debe restablecer la base principal para repetirlo.

## Comprobaciones realizadas

- Publicación Linux de la API y herramienta de presentación sin errores de compilación.
- 98 comprobaciones C#: 66 de roles, 22 de asignación y 10 de alcance. Comprobación JavaScript de modelos del navegador aprobada.
- Ruta vial, lectura, cálculo de recibo, evidencia, posiciones simuladas, corte, reconexión, verificación y cierre mediante servicios de aplicación en `AquaControlDemo`.
- Login publicado con enlace visible a la APK. Descarga anónima de 5.288.997 bytes y coincidencia del SHA-256 con la APK firmada.
- HTTPS válido en principal y demostración. La base SQL y los puertos internos de la API no se publican directamente.
- Respaldo COPY_ONLY de la base principal antes de preparar las cuentas, con CHECKSUM y VERIFYONLY. El padrón principal no se sustituyó por el escenario ficticio.

## Límites para la entrega

El servidor usa SQL Server Developer para desarrollo y pruebas. La dirección temporal depende de la IP de la VM. Para operación permanente quedan pendientes licencia apropiada, dominio estable, respaldos externos programados con prueba de restauración, supervisión de capacidad y aceptación de cámara/GPS en un dispositivo real. Los pagos continúan sin integración bancaria real.

Las credenciales, claves SSH, respaldos y fotografías privadas no deben adjuntarse a Git. Al compartir el proyecto, entregar las credenciales por separado y conservar las evidencias junto con el respaldo SQL: las imágenes no están contenidas dentro del `.bak`.
