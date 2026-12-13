# Recorrido mínimo para los medidores de la UAGRM

Actualización del 12 de diciembre de 2026. El planificador encuentra el **orden de visitas de menor distancia total sobre la red SIG para hasta 12 paradas**, incluidos los diez medidores de práctica de la universidad.

## Qué calcula

El origen es el punto de partida marcado por el supervisor. El destino final es libre: el recorrido termina en el último medidor y **no incluye volver al origen**. La distancia que se minimiza es la suma de tramos de los caminos registrados; el acceso separado desde la vía hasta cada medidor no está incluido en ese total. Los puntos de práctica se situaron sobre caminos cartografiados.

Se conservan los sentidos de circulación, la separación de puentes/túneles, las restricciones de senderos para vehículo/moto y el rechazo de redes desconectadas. El mínimo corresponde al modelo digital: no incorpora tráfico, cierres temporales u obstáculos no registrados. Tampoco convierte el seguimiento GPS en navegación con recálculo automático.

Para cada origen y destino se calcula el camino más corto con Dijkstra. Sobre esa matriz, Held–Karp minimiza el recorrido completo con origen fijo y final libre. La implementación mantiene estados por conjunto de paradas visitadas y último destino, reconstruye el orden ganador y dibuja los tramos reales del grafo. Las distancias dirigidas inaccesibles se mantienen infinitas, ya que un recorrido abierto puede ser válido sin que todos los pares sean alcanzables en ambos sentidos.

El tamaño de la búsqueda exacta está limitado a 12 paradas. Para 13–50 se conserva la cercanía vial y se muestra **Recorrido aproximado**. Se cuentan todas las paradas incluidas, también los pendientes conservados del operario. No se presenta una aproximación como mínimo garantizado.

## Usarlo

1. En el entorno de demostración abrir **Asignaciones y rutas**.
2. Seleccionar lectura y **FICTICIO UAGRM Lector**, o mantenimiento y **FICTICIO UAGRM Técnico**.
3. Buscar **UAGRM** y seleccionar los diez servicios, si siguen siendo elegibles para el trabajo.
4. Marcar el lugar de partida correcto dentro del campus y seleccionar **A pie**.
5. Pulsar **Calcular y revisar ruta**. Debe aparecer **Recorrido de menor distancia**, las paradas numeradas y la distancia total.
6. Revisar y guardar. La APK existente recibe el trazado y el orden persistidos al actualizar sus trabajos; no requiere reinstalarse.

Si los trabajos ya están asignados, usar **Usar órdenes existentes**, elegir el operario y tipo correspondientes e indicar cero órdenes adicionales cuando solo se quieran sus pendientes. Recalcular desde la nueva partida y guardar la asignación.

Los recorridos guardados anteriormente conservan su trazado e historial. No se cambian silenciosamente mientras el operario trabaja. Para aplicar el nuevo mínimo se debe recalcular y guardar una nueva ruta. Si una previsualización corresponde a otra versión del optimizador, el servidor exige recalcular antes de guardar. Los reintentos de una asignación ya guardada siguen devolviendo esa misma asignación, sin duplicarla.

## Integración e integridad

La respuesta de vista previa incorpora `optimizationMethod` e `isOptimalOrder`. El método exacto es `DIJKSTRA_HELD_KARP_OPEN_V1`; el aproximado, `DIJKSTRA_NEAREST_OPEN_V1`. El hash de revisión incluye método, condición de óptimo y secuencia/distancia de las paradas, además de los datos y la red que ya verificaba. La bitácora registra el método utilizado al guardar.

No se modifican tablas, datos SIG, medidores, lecturas ni evidencias por actualizar el algoritmo. No se ejecutan semillas ni migraciones de BD en este despliegue. El rollback del binario conserva los datos y rutas existentes.

## Verificación

- 23 comprobaciones de Scope: ruta física sin atravesar manzanas, sentidos únicos, senderos, desconexiones, caso donde la cercanía añade un rodeo, caso dirigido donde elegir el más cercano impide terminar, origen fijo sin regreso, ubicaciones coincidentes, selección independiente del orden de entrada, límite de cálculo exacto y oráculo de diez paradas por enumeración independiente.
- 49 comprobaciones de Dispatch: mantiene lectura, instalación, mantenimiento, corte/reconexión, permisos, transacciones e idempotencia; una actualización del optimizador invalida vistas previas antiguas en los dos modos del planificador.
- 66 comprobaciones de Roles, modelos JavaScript y compilación Linux correctas.
- La verificación de los diez puntos UAGRM calcula un recorrido exacto de referencia cercano a 1,6 km partiendo del punto 01. Ese valor ya coincidía con la ruta anterior para esa partida: la mejora consiste en garantizar el mínimo del modelo para cualquier partida válida, sin prometer que todo recorrido existente se acorte.

La prueba de cámara/GPS en un teléfono físico sigue siendo una aceptación de campo independiente.
