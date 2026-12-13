# Rutas de instalación y mantenimiento

Actualización del 1 de diciembre de 2026. El planificador de **Asignaciones y rutas** admite lectura, corte, reconexión, instalación y mantenimiento. Los dos modos, selección directa de servicios y planificación de órdenes existentes, usan el mismo cálculo sobre la capa Vías.

## Selección de servicios

| Recorrido | Servicios elegibles | Operario |
| --- | --- | --- |
| Instalación | Contrato y cliente vigentes, código fijo asociado, estado PENDIENTE / PENDIENTE_INSTALACION / EN_INSTALACION, sin instalación vigente ni otra orden de instalación abierta | Técnico |
| Mantenimiento | Contrato y cliente vigentes, código fijo asociado, medidor activo e instalado, estado ACTIVA / PENDIENTE_CORTE / CORTADA, sin otro mantenimiento abierto | Técnico |
| Lectura | Conserva las restricciones de medidor instalado, estado activo, período sin lectura y ausencia de otra lectura abierta | Lector |
| Corte / reconexión | Conservan sus validaciones de aviso/deuda y servicio cortado, respectivamente | Técnico |

Instalación y mantenimiento se identifican por el código del tipo de trabajo, no por `Effect=NINGUNO`: reparación y otras tareas también tienen ese efecto y no deben mezclarse. Las plantillas de actividades siguen saliendo del tipo configurado. Esta entrega no agrega rutas de reparación o cambio de medidor.

## Utilización

1. Entrar como supervisor o administrador en **Asignaciones y rutas**.
2. Seleccionar **Instalación** o **Mantenimiento** y el operario técnico. Indicar supervisor, fecha y las instrucciones.
3. Buscar por cliente, servicio o código fijo. Para mantenimiento también puede buscar por serie del medidor. En instalación se muestra **Sin medidor instalado**: la serie se registrará en campo.
4. Seleccionar servicios y marcar el punto de partida. Elegir a pie, moto o vehículo.
5. Pulsar **Calcular y revisar ruta**. Revisar las paradas, distancia y advertencias. Esta acción no crea órdenes ni instala medidores.
6. Pulsar **Crear órdenes y guardar asignación**. La transacción guarda conjuntamente las órdenes, actividades, asignaciones, ruta y paradas. Un reintento de la misma solicitud no duplica registros.
7. El técnico actualiza **Mis trabajos** en la APK. La API de rutas existente entrega los nuevos recorridos sin requerir reinstalar la APK 0.4.

También puede pulsar **Usar órdenes existentes**, elegir el nuevo tipo de recorrido y planificar las órdenes pendientes de ese tipo. Antes de guardar se revalida que cada servicio siga siendo elegible.

Solo hay un recorrido activo por operario, como en la versión anterior. Guardar uno nuevo reemplaza el trazado activo; no cancela las órdenes anteriores. Los pendientes de la misma categoría se incorporan a la nueva ruta y el total no puede superar 50 paradas. Los trabajos de otras categorías siguen asignados y visibles, aunque quedan fuera del nuevo trazado.

## Ejecución

En instalación, el técnico inicia el trabajo y usa **Registrar instalación / cambio** para seleccionar un medidor disponible e indicar la lectura inicial. Esto activa el servicio pendiente. Después adjunta la fotografía del medidor instalado y registra la visita con GPS, serie y lectura. Completa las actividades y finaliza; el supervisor verifica y cierra.

En mantenimiento, se conserva el medidor instalado y el estado del servicio. Se registran actividades, evidencia, visita y resultado antes de finalizar. Un mantenimiento de un servicio cortado no lo reconecta automáticamente.

## Integridad, verificación y límites

No se necesitan nuevas tablas ni migraciones: RutasCampo admite las categorías y las órdenes conservan su tipo. No se modifica el padrón ni se instalan equipos por calcular o asignar una ruta.

Las pruebas de Dispatch en SQL Server cubren ambos modos de planificación, especialidad del operario, instalaciones sin medidor, rechazo de duplicados, cambios posteriores a la vista previa, separación de otras tareas con efecto NINGUNO, visibilidad de la API móvil y ejecución completa con evidencia/GPS ficticios. Se conservan las regresiones de lectura, corte y reconexión.

Resultado del 1 de diciembre: 46 comprobaciones de Dispatch, 66 de Roles y 10 de Scope (incluida la red vial SQL real), todas aprobadas; comprobación JavaScript y compilación Linux correctas. En el navegador del entorno Azure de demostración se buscaron servicios, se seleccionó el técnico y se calcularon vistas previas de instalación (56 m) y mantenimiento (dos paradas, aproximadamente 0,24 km, incluyendo un pendiente existente). También se verificó la consulta de pendientes en el modo de órdenes existentes. Estas vistas previas no guardaron nuevas operaciones en el servidor. Los guardados y cierres completos se probaron en la base exclusiva de pruebas.

Desde la actualización del 12 de diciembre, el trazado usa Dijkstra y optimización exacta del orden para hasta 12 paradas, incluido el campus UAGRM; para recorridos mayores conserva la aproximación por cercanía. Ver `18_Ruta_Optima_Campus.md`. No dispone de tráfico en tiempo real. Sigue pendiente la aceptación del recorrido con cámara y GPS en un teléfono físico: las pruebas automatizadas no sustituyen esa comprobación.
