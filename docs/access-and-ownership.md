# Acceso y propiedad de recursos

Las rutas de negocio requieren Bearer. AccountId se obtiene de la sesión; nunca se acepta desde el cuerpo para conceder propiedad. Consultar recursos de otra cuenta devuelve 404; operar sin plan pagado y vigente devuelve 403.

Reportes: pago de consulta y publicación no conceden cobertura de monitoreo. Las confirmaciones se limitan al propietario y son idempotentes. Flotas consulta Suscripciones mediante IFleetEntitlements; los agregados no comparten entidades.

Suscripciones: las cotizaciones y la capacidad se calculan en el servidor. No se aceptan importes ni límites enviados por el navegador como autoridad. Una suscripción empresarial necesita cinco vehículos de la misma cuenta. Las pruebas SubscriptionAccessTests cubren aislamiento, estados no pagados y traducción del permiso.

Verificar con `dotnet test tests/FleetProof.UnitTests` y `node scripts/consultation-smoke.mjs` sobre una base local. No usar cuentas de compañeros ni ejecutar pruebas destructivas en producción.
