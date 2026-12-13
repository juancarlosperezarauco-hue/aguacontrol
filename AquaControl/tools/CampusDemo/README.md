# Diez puntos de práctica — módulos UAGRM

Carga explícita de **diez medidores ficticios** en `AquaControlDemo`. Nunca se ejecuta al iniciar la API ni acepta la base operativa `AquaControlDev`. Incluye clientes, cuentas, conexiones, códigos SIG, instalaciones y tarifa de práctica, además de caminos públicos OSM para calcular recorridos a pie. No sustituye las capas originales de San Ignacio.

Ubicación cartográfica: Ciudadela Universitaria UAGRM, [OSM way 326801503](https://www.openstreetmap.org/way/326801503). La UAGRM identifica sus módulos universitarios sobre la Av. Busch entre segundo y tercer anillo en su [sitio institucional](https://uagrm.edu.bo/facultades/fccascgf). Los puntos son posiciones **de referencia sobre caminos cartografiados**, cerca de módulos; no representan medidores reales ni cuentan con verificación física.

Fuente de la cartografía, consultada el 12 de diciembre de 2026: `https://api.openstreetmap.org/api/0.6/map.json?bbox=-63.1992455,-17.7793482,-63.1922142,-17.7725653`. Datos derivados © OpenStreetMap contributors, [ODbL 1.0](https://www.openstreetmap.org/copyright). El generador conserva un componente conectado, excluye accesos marcados privados/no permitidos y evita puntos dentro de edificios cartografiados. La selección de referencias exteriores no acredita acceso físico ni identifica equipos de agua.

```powershell
dotnet run --project tools/CampusDemo -- --verify-data tools/CampusDemo/data/uagrm-demo.json
dotnet publish tools/CampusDemo -c Release -r linux-x64 --self-contained false -o .local/campus/tools
```

El modo `--verify-data` comprueba los diez puntos y el recorrido peatonal sin conexión SQL. Para cargar se ejecuta `dotnet CampusDemo.dll --seed datos.json` con `ConnectionStrings__Aqua` privado apuntando exclusivamente a AquaControlDemo y `CAMPUS_PRIVATE` a una carpeta privada. El modo `--test` solo acepta AquaControlCampusTests y crea allí el modelo de prueba. La carga agrupa los diez servicios y las nuevas vías en una transacción y conserva operaciones previas al repetir; si hay una carga incompleta, se detiene para revisión sin borrar datos.

Se crean `campus.lector` y `campus.tecnico`, con contraseñas aleatorias en `campus-accounts.json`, fuera de Git y de la carpeta web. Son cuentas exclusivas de demostración; permiten planificar en el campus sin incorporar los trabajos pendientes de San Ignacio de otros operarios. La carga no crea órdenes, facturas, lecturas, fotos ni posiciones GPS ficticias. El informe queda en `campus-report.json`.

## Usarlos en la presentación

1. Abrir `https://demo-aquacontrol.20-25-26-113.sslip.io/` con una cuenta administradora o supervisora de **ese entorno**.
2. En **Capas y búsqueda SIG**, buscar **UAGRM**: se muestran `DEMO-UAGRM-01` a `DEMO-UAGRM-10`. Todos comienzan activos, con medidor instalado, para prácticas de lectura y mantenimiento.
3. En **Asignaciones y rutas**, seleccionar lectura y **FICTICIO UAGRM Lector**, o mantenimiento y **FICTICIO UAGRM Técnico**. Buscar UAGRM, seleccionar hasta diez servicios, marcar la partida dentro del campus y elegir **A pie**.
4. Revisar y guardar la asignación. Los senderos peatonales no se utilizan en modo vehículo o moto. El recorrido de referencia de diez paradas es aproximadamente 1,6 km; depende del punto de partida elegido. La actualización del cálculo encuentra el mínimo sobre la red registrada para hasta 12 paradas; véase `docs/18_Ruta_Optima_Campus.md`.
5. En la APK configurar **la dirección del entorno de demostración** y acceder con la cuenta campus correspondiente. Iniciar jornada y esperar GPS reciente.
6. Acercarse al punto asignado, iniciar la tarea, adjuntar una fotografía real tomada allí y registrar la visita con la serie ficticia `UAGRM-MED-01` a `UAGRM-MED-10`. La lectura inicial de cada uno es 100 + 10 × número de punto (110 a 200); usar valores posteriores ficticios para el ejercicio.
7. Completar actividades y finalizar; el supervisor verifica y cierra. En una práctica de lectura puede emitirse el recibo interno con la tarifa ficticia de cargo fijo 10 y 2 BOB/m³. No se realiza cobro real.

Antes del recorrido comprobar referencias y acceso en el lugar. Si el docente asigna otra ubicación, un administrador puede ajustar latitud/longitud de la conexión desde **Configuración avanzada → Conexiones** antes de calcular la ruta y crear el trabajo. No basta con mover el teléfono: la orden guarda su destino al crearse. Los códigos SIG mantienen la referencia cartográfica original, mientras que el punto operativo utiliza la ubicación de la conexión. Si el nuevo lugar queda fuera de los caminos disponibles, será necesario incorporar su sendero real.

No manipular instalaciones de agua universitarias: los medidores son simulados para la exposición. La recepción real de fotografías, cámara y GPS en un teléfono físico se valida durante el recorrido, no mediante la carga de datos.

## Cambios y comprobaciones

**Problema:** la red original de San Ignacio no permite calcular una ruta dentro de la UAGRM en Santa Cruz. **Causa:** son áreas geográficas distintas. **Solución:** carga aditiva de 54 vías del campus y diez códigos fijos asociados a servicios ficticios, solo en AquaControlDemo. **Cambio en BD:** se reutilizan las entidades existentes, sin DDL ni eliminación de datos. **Impacto:** rutas a pie del campus disponibles con cuentas dedicadas; el padrón principal no se modifica. Se realizó un respaldo COPY_ONLY de AquaControlDemo con CHECKSUM y VERIFYONLY antes de cargar.

**Problema observado en navegador:** el fondo CARTO mostraba imágenes «API KEY REQUIRED» y Esri Canvas no ofrecía cobertura en ese nivel de detalle. **Solución:** vistas clara y oscura basadas en Esri World Street Map, con un filtro CSS solo sobre las teselas para el modo oscuro, y topográfica por Esri World Topo. Se limita el zoom nativo a 16 para evitar pedir niveles sin cobertura y se mantienen satélite y sin fondo. Se añadió crédito visible a OpenStreetMap para las referencias del campus y se renovó la versión de recursos web. No cambia datos de clientes ni geometrías por corregir el fondo.

Verificación del 12 de diciembre de 2026: generador y carga en AquaControlCampusTests, repetición sin duplicados y rechazo de AquaControlDev; red SQL y vista previa de asignación de diez servicios en AquaControlDemo; 66 pruebas de Roles, 46 de Dispatch y 13 de Scope aprobadas, más las comprobaciones JavaScript. La carga no creó visitas, órdenes, consumos ni evidencias nuevas en el servidor. La aceptación física de cámara y GPS permanece pendiente del recorrido de presentación.
