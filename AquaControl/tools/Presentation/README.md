# Preparación de la demostración académica

Herramienta explícita para crear cuentas de presentación y un entorno separado con clientes ficticios. No se ejecuta al iniciar la API ni forma parte del despliegue automático.

`--accounts` requiere una conexión a `AquaControlDev`: añade `presentacion.admin`, `presentacion.supervisor`, `presentacion.lector` y `presentacion.tecnico` con los roles base existentes. No restablece cuentas existentes y exige cambiar las contraseñas iniciales antes de usar los módulos.

`--demo` requiere una conexión a `AquaControlDemo` nueva. La conexión necesita permiso para crear esa base y leer la cartografía de `AquaControlDev` en la misma instancia. Copia geometrías de manzanas, lotes y vías; crea nueve clientes, conexiones y medidores claramente ficticios. No copia el padrón de clientes ni sus códigos originales. Ejercita lectura y recibo, corte, reconexión, evidencias, GPS, verificación y cierre mediante los servicios de aplicación.

Los puntos GPS y las imágenes de este proceso son **simulados**; no acreditan visitas ni fotografías reales. Se dejan paradas pendientes para una demostración posterior en el móvil. La prueba con cámara y GPS en un teléfono físico sigue siendo necesaria.

Publicación:

```powershell
dotnet publish tools/Presentation/Presentation.csproj -c Release -r linux-x64 --self-contained false -o .local/presentation/tools
Copy-Item tools/Presentation/FICTICIO-evidencia.png .local/presentation/tools/
```

Variables requeridas para la ejecución en el servidor:

| Variable | Contenido |
| --- | --- |
| `ConnectionStrings__Aqua` | Conexión privada a la base del modo elegido |
| `PRESENTATION_PRIVATE` | Directorio privado para credenciales e informe; por defecto `/private` |
| `Storage__EvidencePath` | Carpeta persistente de evidencias de demostración; por defecto `/evidence` |
| `PRESENTATION_IMAGE` | PNG ficticio; por defecto `/tools/FICTICIO-evidencia.png` |

Ejecutar `dotnet Presentation.dll --accounts` o `dotnet Presentation.dll --demo` desde un proceso administrativo aislado. La API normal debe usar después una cuenta SQL limitada. Mantener credenciales, conexión, respaldos y salidas privadas fuera del repositorio y de la carpeta web. En Linux los JSON de credenciales se escriben con permisos 0600.

Se conserva un informe de ejecución en `presentation-report.json`. Si existe, el modo demo no reinicia el escenario. Si una ejecución se interrumpe después de crear clientes, se detiene para revisión; no borra ni repuebla operaciones automáticamente. Respaldar y revisar antes de cualquier recuperación manual.
