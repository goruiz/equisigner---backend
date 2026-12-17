# Levantamiento: bitácora de integraciones externas de Equisigner

**Estado:** propuesta para evaluación; no implementada.

## Necesidad

Contar con un registro controlado y consultable de las transacciones de Equisigner hacia servicios externos, que permita identificar fallos, relacionarlos con el proceso de negocio y facilitar su diagnóstico. Se busca evaluar también el impacto en el tiempo de respuesta, el crecimiento de la base de datos y la operación a largo plazo antes de implementar la solución.

Este documento recoge el levantamiento realizado sobre el código y las decisiones que aún requieren validación. No constituye una especificación aprobada ni implica cambios en las integraciones existentes.

## Situación actual observada

- El módulo utiliza `ILogger` para registrar eventos y errores en los logs de la aplicación y los pods. No se identificó una bitácora centralizada en base de datos que cubra todas las llamadas HTTP externas de Equisigner.
- `IntentoFirma`, `Reintento` y `Reproceso` atienden necesidades del proceso de firma; no son un historial general de cada integración externa.
- `[Auditoria].[AUD_AUDITORIA]` es una tabla de auditoría general; su estructura actual no contempla la información propuesta de llamadas HTTP, duración y correlación.
- Las integraciones utilizan `IHttpClientFactory`; varias crean el cliente predeterminado y Gotenberg utiliza un cliente con nombre. No sería adecuado instrumentar globalmente el cliente predeterminado sin revisar el impacto en otros módulos.
- Algunas integraciones se ejecutan en modo de mejor esfuerzo: registran un error y no interrumpen el flujo principal. El registro propuesto debe preservar ese comportamiento, salvo que se acuerde explícitamente un cambio.
- Un resultado HTTP exitoso no garantiza éxito funcional. Por ejemplo, la carga al gestor documental también interpreta el campo `code` de la respuesta.

## Alcance candidato

Registrar cada intento HTTP saliente del módulo de Firmas. El inventario debe confirmarse antes de la implementación, incluyendo llamadas directas desde manejadores y clientes de infraestructura.

| Integración | Ejemplos de operaciones |
|---|---|
| ECLISOFT | Autenticación, creación de solicitud, carga de documentos e imágenes, OTP, firma y descarga de documentos firmados. |
| Gotenberg | Conversión de HTML a PDF. |
| Microservicio de clientes | Consulta de información del cliente. |
| Gestor documental | Carga y descarga de documentos. |
| CRM y servicios satélite | Consultas, actualizaciones y eventos. |
| Redirecciones | Callbacks configurados para aplicaciones. |
| Servicio de QR | Procesamiento utilizado en el envío al siguiente firmante. |

SMTP y Azure Service Bus no son HTTP y se proponen fuera de la primera fase. Su incorporación posterior a la bitácora requiere definir datos y estados apropiados para cada transporte. El worker externo tiene su propia ejecución y almacenamiento: instrumentar esta API no registraría automáticamente las llamadas iniciadas por ese worker.

## Modelo propuesto

Crear una tabla común, tentativamente `[Equisigner].[TransaccionIntegracion]`, con una fila por intento de llamada y no una fila por proceso completo. El nombre y las columnas definitivas se validarán en el diseño.

| Categoría | Datos candidatos |
|---|---|
| Identificación | `Id`, integración y operación. |
| Correlación | Identificador de correlación, identificador de operación y, cuando estén disponibles, GUID de solicitud, detalle y documento. |
| Destino | Método HTTP y destino seguro o identificador lógico de endpoint. |
| Tiempo | Inicio, fin y duración en milisegundos. |
| Resultado | Estado, código HTTP, código funcional del proveedor, categoría de error y mensaje seguro limitado. |
| Seguimiento | Número de intento cuando pueda determinarse, referencia externa segura, instancia y ambiente. |
| Auditoría | Fecha de creación y usuario cuando se disponga de uno. |

Los identificadores de negocio pueden ser opcionales: algunas llamadas ocurren antes de persistir una solicitud o dentro de operaciones que posteriormente pueden revertirse. No se propone una FK obligatoria que impida conservar esos registros.

### Estados candidatos

`EnProceso`, `Exitoso`, `ErrorHttp`, `ErrorFuncional`, `ErrorComunicacion`, `TiempoAgotado`, `Cancelado` y `ResultadoIncierto` son categorías propuestas. Debe definirse cómo representar por separado la causa técnica y la certeza sobre el resultado: un timeout, una cancelación o una desconexión después del envío pueden dejar incierto si el proveedor ejecutó la operación.

Un registro que permanezca `EnProceso` tras la caída de un pod deberá quedar disponible para revisión o conciliación. **No se debe reenviar ni volver a firmar automáticamente por el solo hecho de existir un registro pendiente o incierto.**

## Rendimiento y alternativas de escritura

El diseño inicial contempla una escritura antes de llamar al proveedor y otra para completar el resultado. Esto permite dejar constancia del inicio, pero añade latencia y carga a SQL Server; en flujos con varias llamadas el costo se acumula. No hay mediciones del impacto real todavía.

| Alternativa | Ventajas y riesgos a evaluar |
|---|---|
| Escritura directa en base de datos | Permite registrar el inicio antes del envío; agrega espera, transacciones y dependencia de la disponibilidad de SQL. |
| Cola durable y consumidor | Desacopla el almacenamiento SQL del proceso principal; agrega costo de publicación, infraestructura, retraso de consulta y tratamiento de duplicados. Para garantizar constancia previa al envío debe confirmarse la publicación durable antes de llamar al proveedor. |
| Cola solo en memoria | Reduce la espera por escritura, pero puede perder registros ante reinicios o fallas del pod; no se recomienda como único mecanismo de auditoría. |

Se propone medir en pruebas representativas la latencia agregada, los percentiles, el rendimiento y el comportamiento bajo concurrencia y carga masiva antes de elegir una alternativa. La conexión y el tiempo de espera del registro deben ser acotados, sin compartir la transacción de negocio si se requiere que el historial sobreviva a su rollback.

### Disponibilidad frente a garantía de auditoría

Es necesario aprobar una de estas políticas:

1. **Mejor esfuerzo:** si no se puede guardar la bitácora, emitir log estructurado y alerta, manteniendo el comportamiento de la integración. Esto no garantiza un historial completo durante una caída de la persistencia.
2. **Registro previo obligatorio:** si no se puede confirmar el registro inicial, no ejecutar la llamada externa. Esto mejora la garantía de registro, pero afecta la disponibilidad y cambia el comportamiento actual.

Si la actualización final falla después de que el proveedor respondió, no se debe repetir la llamada como solución. El registro inicial puede quedar pendiente y requerirá conciliación. La elección de política debe revisarse por criticidad de integración.

## Crecimiento de datos y organización de tablas

El crecimiento esperado es aproximadamente proporcional al número de llamadas e intentos, no exponencial:

```text
Registros diarios = procesos diarios × llamadas promedio por proceso × factor de intentos
Registros retenidos ≈ registros diarios × días de retención
```

Ejemplo ilustrativo, no una proyección medida: 10.000 procesos diarios con 8 llamadas por proceso y un intento por llamada producen 80.000 registros diarios; con 90 días serían aproximadamente 7,2 millones. El espacio real depende del tamaño de fila, índices, duplicados, mantenimiento y log transaccional.

### Una tabla común o una por integración

Una tabla por integración no elimina el crecimiento ni reduce automáticamente el número de escrituras. La recomendación inicial es **una tabla común de metadatos**, porque facilita seguir una solicitud de extremo a extremo y mantener un esquema uniforme. Se evaluarían tablas separadas si hay retenciones legales distintas, permisos incompatibles, estructuras muy diferentes o una integración con volumen excepcional.

Medidas propuestas para cualquiera de las alternativas:

- Acordar un período de retención; **90 días es solo un ejemplo pendiente de aprobación**.
- Depurar por lotes y, si corresponde, archivar antes de eliminar.
- Limitar mensajes y seleccionar pocos índices según consultas reales.
- Monitorear tamaño de datos e índices, crecimiento del log transaccional, tiempos de consulta y de depuración.
- Evaluar particionamiento solo si las mediciones de volumen y mantenimiento lo justifican.

## Seguridad y privacidad

Registrar por defecto solo metadatos necesarios. No almacenar cuerpos completos de solicitudes o respuestas, cabeceras completas, PDF, Base64, HTML, imágenes, OTP, contraseñas, tokens, claves privadas ni certificados.

No registrar identificaciones, teléfonos, correos u otros datos personales sin una política aprobada de protección y acceso. Usar identificadores internos de correlación en lo posible. Los mensajes de excepción y respuestas del proveedor pueden contener datos sensibles: aplicar sanitización y límites explícitos, no confiar solo en truncarlos.

Evitar URL completas: parámetros y segmentos pueden contener identificadores o secretos. Preferir nombres lógicos de operación y rutas normalizadas previamente permitidas. Las consultas y la administración de la bitácora deben tener autorización específica y un criterio de acceso de mínimo privilegio.

## Instrumentación y consulta propuestas

- Usar clientes HTTP identificados para el módulo y un componente común de instrumentación, por ejemplo un `DelegatingHandler`, para capturar transporte, tiempos y código HTTP sin alterar el contenido enviado.
- Complementar el registro desde cada integración con el resultado funcional y errores de lectura o deserialización. El handler por sí solo no puede determinar todos los resultados de negocio.
- Propagar explícitamente la correlación y el contexto de negocio, contemplando procesamiento masivo concurrente y trabajos sin petición HTTP; no depender exclusivamente de `HttpContext`.
- No introducir nuevos reintentos, ni modificar el wire format, los timeouts o el tratamiento actual de fallos como efecto indirecto de la instrumentación.
- Evaluar endpoints autenticados y autorizados para listar y consultar por identificador. Filtros candidatos: rango de fechas, integración, operación, estado, código HTTP, solicitud y correlación; paginación obligatoria.

## Plan de implementación para evaluación

1. **Medición y decisiones:** inventariar todas las llamadas y sus volúmenes, conocer picos masivos y tiempos actuales; acordar garantía de registro, privacidad, retención y permisos.
2. **Diseño y persistencia:** definir esquema e índices, mecanismo de registro, correlación, migración de base de datos, límites de tiempo y tratamiento de caídas de SQL o de la cola.
3. **Piloto controlado:** instrumentar ECLISOFT, Gotenberg y clientes, y medir impacto. Evaluar particularmente operaciones no idempotentes o con resultado incierto.
4. **Cobertura restante:** incorporar gestor documental, CRM, redirecciones y QR tras validar el inventario y los resultados del piloto.
5. **Operación:** habilitar consulta autorizada, alertas, retención y depuración; desplegar gradualmente por ambiente con seguimiento de volumen, latencia y errores.

### Validaciones mínimas

- HTTP exitoso, errores 400/500/503/504 y HTTP exitoso con error funcional.
- Timeout, cancelación, respuesta inválida y pérdida de conexión antes y después del envío.
- Fallo al registrar inicio o fin, rollback de negocio y terminación del pod con registro pendiente.
- Procesos masivos simultáneos, correlación correcta, un registro por intento y ausencia de escrituras o llamadas externas duplicadas.
- Sanitización de mensajes, rutas y errores; no persistencia de documentos ni credenciales.
- Comparación de latencia y carga con y sin instrumentación; pruebas de consulta, retención y depuración.

## Decisiones pendientes

1. ¿Se registrarán éxitos y fallos, o solo fallos? Registrar ambos facilita reconstruir el flujo, pero incrementa el volumen.
2. ¿Se permite continuar sin bitácora o se bloquea cada integración si falla el registro previo? ¿La política varía por operación?
3. ¿Cuál es el volumen diario y de pico por integración y cuántos intentos se esperan?
4. ¿Qué retención, archivo, restricciones legales y presupuesto de almacenamiento aplican por ambiente?
5. ¿Quién puede consultar los registros y qué información funcional es indispensable?
6. ¿Se utilizará SQL directamente o una cola durable existente, y qué disponibilidad y costo se aceptan?
7. ¿El alcance posterior incluirá SMTP, Service Bus y el worker externo?
