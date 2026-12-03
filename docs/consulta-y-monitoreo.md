# Consulta vehicular y monitoreo — cambios locales

## Flujo implementado

1. Cuenta nueva: dashboard sin vehículos, reportes ni monitoreos.
2. Consulta vehicular: se ingresa una placa; se acepta HUV123 o HUV-123.
3. Se crea una consulta pendiente y se muestra un QR no pagable.
4. Confirmar el pago simulado inicia procesamiento en el backend.
5. El progreso se conserva en PostgreSQL y puede recuperarse con el identificador de la consulta. El procesamiento es una simulación de cinco segundos, no un extractor de fuentes oficiales.
6. Se publica el reporte, se muestra el PDF y se permite descargarlo. Consultar no incorpora automáticamente una placa a Flota.
7. Agregar a Flota solicita los datos del vehículo y, sin plan vigente, el pago simulado de una suscripción. El pago del reporte no reemplaza esta suscripción.
8. Después del pago se registra la placa y se activa el monitoreo. Una suscripción ya vigente se reutiliza. No se duplican vehículos ni monitoreos activos.

## Backend

- POST /api/v1/reports/consultations
- POST /api/v1/reports/{id}/payment-confirmation
- GET /api/v1/reports/{id}/processing
- POST /api/v1/reports/{id}/vehicle

Las operaciones requieren sesión y propiedad del reporte. La confirmación repetida no reinicia el procesamiento. El alta desde reporte exige permiso de suscripción mediante el puerto IFleetEntitlements y su ACL existente. La inscripción en Vehicle Information se realiza mediante IReportVehicleRegistration; Report Management no manipula la entidad Vehicle. Se conserva el registro y actualización de reportes anteriores.

La migración PaidSubscriptionCoverage añade vigencia, capacidad y montos de suscripción. Ejecutar `dotnet ef database update` antes de iniciar el backend actualizado. Las suscripciones antiguas sin vigencia no conceden acceso hasta una nueva confirmación simulada.

## Verificación

- 20 pruebas del frontend aprobadas y build correcto.
- 19 pruebas unitarias del backend aprobadas.
- scripts/consultation-smoke.mjs: consulta impaga bloqueada, pago repetido idempotente, aislamiento de cuentas, procesamiento persistido, publicación, bloqueo sin plan, rechazo tras cancelar plan y registro concurrente sin duplicar placas.
- scripts/smoke.mjs: regresión de seis contextos aprobada.
- Recorrido manual en navegador: cuenta nueva, placa, QR, progreso, PDF, suscripción y monitoreo persistido después de recargar.
- PDF descargado desde el botón y conservado como evidencia.


## Alcance

Pago y extracción simulados. Monitoreo existente desde la vista abierta. Todo permanece local.

## Cobertura y precios

`GET /api/v1/subscriptions/quote?plan=weekly&audience=business` calcula la cotización en el servidor. El precio semanal particular es S/ 9 por un vehículo; el empresarial es S/ 7.65 por vehículo desde cinco registrados. El pago cubre la cantidad calculada al contratar, no vehículos ilimitados. Las confirmaciones repetidas conservan la fecha de fin y la capacidad. Los períodos son siete días, un mes calendario o un año calendario. Un plan vencido o cancelado no autoriza nuevas revisiones ni activaciones.
