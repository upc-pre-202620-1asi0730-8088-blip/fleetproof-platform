# Contrato HTTP de FleetProof — verificación local TB2

Verificado el 30/11/2026 contra PostgreSQL local desechable. Base: `http://127.0.0.1:5081/api/v1`. Swagger: `http://127.0.0.1:5081/swagger/index.html`. Estas mejoras no se han desplegado en Render.

Las solicitudes usan `Content-Type: application/json`. Las operaciones privadas requieren `Authorization: Bearer <token>` obtenido con sign-in. Los GUID de ejemplos corresponden a datos sintéticos eliminados al finalizar; en una ejecución nueva se sustituyen por los identificadores devueltos por el servidor. Los tokens y las contraseñas se han retirado del registro.

## Operaciones verificadas

### GET /api/v1/health
Check API and database availability.

Autenticación: no requerida.

Respuesta HTTP 200:
```json
{
  "status": "ok"
}
```

### POST /api/v1/authentication/sign-up
Register an account.

Autenticación: no requerida.

Solicitud:
```json
{
  "username": "contract_9991fc53",
  "password": "<test-value>"
}
```

Respuesta HTTP 201:
```json
{
  "message": "Account created"
}
```

### POST /api/v1/authentication/sign-in
Sign in and obtain a Bearer token.

Autenticación: no requerida.

Solicitud:
```json
{
  "username": "contract_9991fc53",
  "password": "<test-value>"
}
```

Respuesta HTTP 200:
```json
{
  "id": "90c62eb0-0b71-480c-8a63-8be2151bdf19",
  "username": "contract_9991fc53",
  "role": "user",
  "token": "<test-value>"
}
```

### GET /api/v1/account
Read the current account.

Autenticación: Bearer.

Respuesta HTTP 200:
```json
{
  "id": "90c62eb0-0b71-480c-8a63-8be2151bdf19",
  "username": "contract_9991fc53",
  "role": "user"
}
```

### POST /api/v1/vehicles
Create vehicles.

Autenticación: Bearer.

Solicitud:
```json
{
  "plate": "TB2-999",
  "type": "Sedan",
  "site": "Lima",
  "owner": "Demo account",
  "risk": "low",
  "monitored": false
}
```

Respuesta HTTP 201:
```json
{
  "id": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "plate": "TB2-999",
  "type": "Sedan",
  "site": "Lima",
  "owner": "Demo account",
  "risk": "low",
  "monitored": false
}
```

### GET /api/v1/vehicles
Read vehicles.

Autenticación: Bearer.

Respuesta HTTP 200:
```json
[
  {
    "id": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
    "plate": "TB2-999",
    "type": "Sedan",
    "site": "Lima",
    "owner": "Demo account",
    "risk": "low",
    "monitored": false
  }
]
```

### GET /api/v1/vehicles/{id}
Read vehicles.

Autenticación: Bearer.
Parámetro de ruta: `id`, UUID de un recurso propio.

Respuesta HTTP 200:
```json
{
  "id": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "plate": "TB2-999",
  "type": "Sedan",
  "site": "Lima",
  "owner": "Demo account",
  "risk": "low",
  "monitored": false
}
```

### PUT /api/v1/vehicles/{id}
Update vehicles.

Autenticación: Bearer.
Parámetro de ruta: `id`, UUID de un recurso propio.

Solicitud:
```json
{
  "id": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "plate": "TB2-999",
  "type": "Sedan",
  "site": "Callao",
  "owner": "Demo account",
  "risk": "low",
  "monitored": false
}
```

Respuesta HTTP 200:
```json
{
  "id": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "plate": "TB2-999",
  "type": "Sedan",
  "site": "Callao",
  "owner": "Demo account",
  "risk": "low",
  "monitored": false
}
```

### GET /api/v1/subscriptions
Read subscriptions.

Autenticación: Bearer.

Respuesta HTTP 200:
```json
[]
```

### POST /api/v1/subscriptions
Create subscriptions.

Autenticación: Bearer.

Solicitud:
```json
{
  "service": "fleet",
  "plan": "monthly",
  "audience": "business",
  "status": "active",
  "paymentStatus": "completed"
}
```

Respuesta HTTP 201:
```json
{
  "id": "7c6b3e76-b4e7-4905-80f1-f1acf80e6ff9",
  "service": "fleet",
  "plan": "monthly",
  "status": "active",
  "paymentStatus": "completed",
  "audience": "business"
}
```

### PUT /api/v1/subscriptions/{id}
Update subscriptions.

Autenticación: Bearer.
Parámetro de ruta: `id`, UUID de un recurso propio.

Solicitud:
```json
{
  "id": "7c6b3e76-b4e7-4905-80f1-f1acf80e6ff9",
  "service": "fleet",
  "plan": "annual",
  "status": "active",
  "paymentStatus": "completed",
  "audience": "business"
}
```

Respuesta HTTP 200:
```json
{
  "id": "7c6b3e76-b4e7-4905-80f1-f1acf80e6ff9",
  "service": "fleet",
  "plan": "annual",
  "status": "active",
  "paymentStatus": "completed",
  "audience": "business"
}
```

### POST /api/v1/fleets
Create fleets.

Autenticación: Bearer.

Solicitud:
```json
{
  "name": "Fleet demo"
}
```

Respuesta HTTP 201:
```json
{
  "id": "e8f1a176-b7d7-4a93-9e29-959f635e4e99",
  "name": "Fleet demo"
}
```

### GET /api/v1/fleets
Read fleets.

Autenticación: Bearer.

Respuesta HTTP 200:
```json
[
  {
    "id": "e8f1a176-b7d7-4a93-9e29-959f635e4e99",
    "name": "Fleet demo"
  }
]
```

### POST /api/v1/assignments
Create assignments.

Autenticación: Bearer.

Solicitud:
```json
{
  "fleetId": "e8f1a176-b7d7-4a93-9e29-959f635e4e99",
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "responsible": "Demo responsible"
}
```

Respuesta HTTP 201:
```json
{
  "id": "2e428904-2d0d-4f64-9340-fd86500166df",
  "fleetId": "e8f1a176-b7d7-4a93-9e29-959f635e4e99",
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "responsible": "Demo responsible"
}
```

### GET /api/v1/assignments
Read assignments.

Autenticación: Bearer.

Respuesta HTTP 200:
```json
[
  {
    "id": "2e428904-2d0d-4f64-9340-fd86500166df",
    "fleetId": "e8f1a176-b7d7-4a93-9e29-959f635e4e99",
    "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
    "responsible": "Demo responsible"
  }
]
```

### POST /api/v1/reports
Create reports.

Autenticación: Bearer.

Solicitud:
```json
{
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "plate": "TB2-999",
  "status": "published",
  "serviceType": "fleet",
  "paymentStatus": "none",
  "findings": []
}
```

Respuesta HTTP 201:
```json
{
  "id": "7d56dcdd-9916-49f7-95ca-ced4b44b758c",
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "plate": "TB2-999",
  "status": "published",
  "requestedAt": "2026-12-01T00:01:33.370439+00:00",
  "findings": [
    {
      "source": "Consulta Vehicular",
      "dateChecked": "2026-12-01",
      "result": "Vehiculo registrado",
      "summary": "Placa TB2-999.",
      "evidence": "Ficha vehicular",
      "simulated": true
    },
    {
      "source": "SOAT",
      "dateChecked": "2026-12-01",
      "result": "SOAT vigente",
      "summary": "La poliza figura vigente a la fecha del reporte.",
      "evidence": "Certificado SOAT",
      "simulated": true
    },
    {
      "source": "SBS Accidentes",
      "dateChecked": "2026-12-01",
      "result": "Sin accidentes registrados",
      "summary": "No se muestran incidencias para esta placa.",
      "evidence": "Historial SBS",
      "simulated": true
    }
  ],
  "paymentStatus": "none",
  "serviceType": "fleet",
  "make": null,
  "model": null
}
```

### GET /api/v1/reports
Read reports.

Autenticación: Bearer.

Respuesta HTTP 200:
```json
[
  {
    "id": "7d56dcdd-9916-49f7-95ca-ced4b44b758c",
    "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
    "plate": "TB2-999",
    "status": "published",
    "requestedAt": "2026-12-01T00:01:33.370439+00:00",
    "findings": [
      {
        "source": "Consulta Vehicular",
        "dateChecked": "2026-12-01",
        "result": "Vehiculo registrado",
        "summary": "Placa TB2-999.",
        "evidence": "Ficha vehicular",
        "simulated": true
      },
      {
        "source": "SOAT",
        "dateChecked": "2026-12-01",
        "result": "SOAT vigente",
        "summary": "La poliza figura vigente a la fecha del reporte.",
        "evidence": "Certificado SOAT",
        "simulated": true
      },
      {
        "source": "SBS Accidentes",
        "dateChecked": "2026-12-01",
        "result": "Sin accidentes registrados",
        "summary": "No se muestran incidencias para esta placa.",
        "evidence": "Historial SBS",
        "simulated": true
      }
    ],
    "paymentStatus": "none",
    "serviceType": "fleet",
    "make": null,
    "model": null
  }
]
```

### PUT /api/v1/reports/{id}
Update reports.

Autenticación: Bearer.
Parámetro de ruta: `id`, UUID de un recurso propio.

Solicitud:
```json
{
  "id": "7d56dcdd-9916-49f7-95ca-ced4b44b758c",
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "plate": "TB2-999",
  "status": "published",
  "requestedAt": "2026-12-01T00:01:33.370439+00:00",
  "findings": [
    {
      "source": "Consulta Vehicular",
      "dateChecked": "2026-12-01",
      "result": "Vehiculo registrado",
      "summary": "Placa TB2-999.",
      "evidence": "Ficha vehicular",
      "simulated": true
    },
    {
      "source": "SOAT",
      "dateChecked": "2026-12-01",
      "result": "SOAT vigente",
      "summary": "La poliza figura vigente a la fecha del reporte.",
      "evidence": "Certificado SOAT",
      "simulated": true
    },
    {
      "source": "SBS Accidentes",
      "dateChecked": "2026-12-01",
      "result": "Sin accidentes registrados",
      "summary": "No se muestran incidencias para esta placa.",
      "evidence": "Historial SBS",
      "simulated": true
    }
  ],
  "paymentStatus": "none",
  "serviceType": "fleet",
  "make": null,
  "model": null
}
```

Respuesta HTTP 200:
```json
{
  "id": "7d56dcdd-9916-49f7-95ca-ced4b44b758c",
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "plate": "TB2-999",
  "status": "published",
  "requestedAt": "2026-12-01T00:01:33.370439+00:00",
  "findings": [
    {
      "source": "Consulta Vehicular",
      "dateChecked": "2026-12-01",
      "result": "Vehiculo registrado",
      "summary": "Placa TB2-999.",
      "evidence": "Ficha vehicular",
      "simulated": true
    },
    {
      "source": "SOAT",
      "dateChecked": "2026-12-01",
      "result": "SOAT vigente",
      "summary": "La poliza figura vigente a la fecha del reporte.",
      "evidence": "Certificado SOAT",
      "simulated": true
    },
    {
      "source": "SBS Accidentes",
      "dateChecked": "2026-12-01",
      "result": "Sin accidentes registrados",
      "summary": "No se muestran incidencias para esta placa.",
      "evidence": "Historial SBS",
      "simulated": true
    }
  ],
  "paymentStatus": "none",
  "serviceType": "fleet",
  "make": null,
  "model": null
}
```

### POST /api/v1/cases
Create cases.

Autenticación: Bearer.

Solicitud:
```json
{
  "reportId": "7d56dcdd-9916-49f7-95ca-ced4b44b758c",
  "plate": "TB2-999",
  "title": "Review vehicle documentation",
  "status": "open",
  "severity": "medium",
  "responsible": "Demo responsible",
  "note": "",
  "evidence": "",
  "dueDate": ""
}
```

Respuesta HTTP 201:
```json
{
  "id": "f436e1ba-34c2-439f-aa58-15a1f5d11fd1",
  "reportId": "7d56dcdd-9916-49f7-95ca-ced4b44b758c",
  "plate": "TB2-999",
  "title": "Review vehicle documentation",
  "severity": "medium",
  "status": "open",
  "responsible": "Demo responsible",
  "dueDate": "",
  "evidence": "",
  "note": ""
}
```

### GET /api/v1/cases
Read cases.

Autenticación: Bearer.

Respuesta HTTP 200:
```json
[
  {
    "id": "f436e1ba-34c2-439f-aa58-15a1f5d11fd1",
    "reportId": "7d56dcdd-9916-49f7-95ca-ced4b44b758c",
    "plate": "TB2-999",
    "title": "Review vehicle documentation",
    "severity": "medium",
    "status": "open",
    "responsible": "Demo responsible",
    "dueDate": "",
    "evidence": "",
    "note": ""
  }
]
```

### PUT /api/v1/cases/{id}
Update cases.

Autenticación: Bearer.
Parámetro de ruta: `id`, UUID de un recurso propio.

Solicitud:
```json
{
  "id": "f436e1ba-34c2-439f-aa58-15a1f5d11fd1",
  "reportId": "7d56dcdd-9916-49f7-95ca-ced4b44b758c",
  "plate": "TB2-999",
  "title": "Review vehicle documentation",
  "severity": "medium",
  "status": "resolved",
  "responsible": "Demo responsible",
  "dueDate": "",
  "evidence": "https://example.com/demo-evidence",
  "note": "Demo resolution checked"
}
```

Respuesta HTTP 200:
```json
{
  "id": "f436e1ba-34c2-439f-aa58-15a1f5d11fd1",
  "reportId": "7d56dcdd-9916-49f7-95ca-ced4b44b758c",
  "plate": "TB2-999",
  "title": "Review vehicle documentation",
  "severity": "medium",
  "status": "resolved",
  "responsible": "Demo responsible",
  "dueDate": "",
  "evidence": "https://example.com/demo-evidence",
  "note": "Demo resolution checked"
}
```

### POST /api/v1/monitorings
Create monitorings.

Autenticación: Bearer.

Solicitud:
```json
{
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "intervalMinutes": 5,
  "status": "active"
}
```

Respuesta HTTP 201:
```json
{
  "id": "68f0180f-9ce7-461c-a110-dd8ee06eeaac",
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "intervalMinutes": 5,
  "status": "active",
  "snapshot": {
    "plate": "TB2-999",
    "risk": "low",
    "site": "Callao",
    "owner": "Demo account",
    "type": "Sedan"
  },
  "lastCheckedAt": "",
  "nextCheckAt": "2026-12-01T00:06:33.3935360+00:00"
}
```

### GET /api/v1/monitorings
Read monitorings.

Autenticación: Bearer.

Respuesta HTTP 200:
```json
[
  {
    "id": "68f0180f-9ce7-461c-a110-dd8ee06eeaac",
    "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
    "intervalMinutes": 5,
    "status": "active",
    "snapshot": {
      "risk": "low",
      "site": "Callao",
      "type": "Sedan",
      "owner": "Demo account",
      "plate": "TB2-999"
    },
    "lastCheckedAt": "",
    "nextCheckAt": "2026-12-01T00:06:33.3935360+00:00"
  }
]
```

### POST /api/v1/alerts
Create alerts.

Autenticación: Bearer.

Solicitud:
```json
{
  "monitoringId": "68f0180f-9ce7-461c-a110-dd8ee06eeaac",
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3"
}
```

Respuesta HTTP 201:
```json
{
  "id": "cab73030-5dda-44b3-9d8b-236fc112122d",
  "monitoringId": "68f0180f-9ce7-461c-a110-dd8ee06eeaac",
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "changes": [
    {
      "field": "risk",
      "before": "low",
      "after": "high"
    }
  ],
  "createdAt": "2026-12-01T00:01:33.402597+00:00"
}
```

### GET /api/v1/alerts
Read alerts.

Autenticación: Bearer.

Respuesta HTTP 200:
```json
[
  {
    "id": "cab73030-5dda-44b3-9d8b-236fc112122d",
    "monitoringId": "68f0180f-9ce7-461c-a110-dd8ee06eeaac",
    "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
    "changes": [
      {
        "field": "risk",
        "before": "low",
        "after": "high"
      }
    ],
    "createdAt": "2026-12-01T00:01:33.402597+00:00"
  }
]
```

### PUT /api/v1/monitorings/{id}
Update monitorings.

Autenticación: Bearer.
Parámetro de ruta: `id`, UUID de un recurso propio.

Solicitud:
```json
{
  "id": "68f0180f-9ce7-461c-a110-dd8ee06eeaac",
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "intervalMinutes": 5,
  "status": "active",
  "snapshot": {
    "plate": "TB2-999",
    "risk": "low",
    "site": "Callao",
    "owner": "Demo account",
    "type": "Sedan"
  },
  "lastCheckedAt": "2026-12-01T00:01:33.406Z",
  "nextCheckAt": "2026-12-01T00:06:33.3935360+00:00"
}
```

Respuesta HTTP 200:
```json
{
  "id": "68f0180f-9ce7-461c-a110-dd8ee06eeaac",
  "vehicleId": "282ab81b-aa02-456a-8e37-b12a7ba733a3",
  "intervalMinutes": 5,
  "status": "active",
  "snapshot": {
    "plate": "TB2-999",
    "risk": "high",
    "site": "Callao",
    "owner": "Demo account",
    "type": "Sedan"
  },
  "lastCheckedAt": "2026-12-01T00:01:33.406Z",
  "nextCheckAt": "2026-12-01T00:06:33.4135380+00:00"
}
```

### GET /api/v1/monitorings/{id}/checks
Read monitoring check history.

Autenticación: Bearer.
Parámetro de ruta: `id`, UUID de un recurso propio.
Devuelve hasta 50 revisiones, de más reciente a más antigua; un monitoreo sin historial devuelve `[]`.

Respuesta HTTP 200:
```json
[
  {
    "id": "2a0814cb-d4f9-4499-84a1-fcf342ae0b57",
    "checkedAt": "2026-12-01T00:01:33.406Z",
    "result": "change_detected"
  }
]
```

### PATCH /api/v1/account
Update username or password.

Autenticación: Bearer.

Solicitud:
```json
{
  "username": "contract_9991fc53_updated",
  "currentPassword": "<test-value>"
}
```

Respuesta HTTP 200:
```json
{
  "id": "90c62eb0-0b71-480c-8a63-8be2151bdf19",
  "username": "contract_9991fc53_updated",
  "role": "user",
  "signInRequired": false
}
```

### DELETE /api/v1/account
Delete the current account and its data.

Autenticación: Bearer.

Solicitud:
```json
{
  "currentPassword": "<test-value>"
}
```

Respuesta HTTP 204:
Sin cuerpo de respuesta.

## Errores capturados

| Operación | Estado | Respuesta observada |
|---|---|---|
| `GET /api/v1/vehicles` | 401 | `null` |
| `POST /api/v1/vehicles` | 400 | `{"message": "Invalid vehicle details"}` |
| `POST /api/v1/vehicles` | 409 | `{"message": "Plate already registered"}` |
| `GET /api/v1/vehicles/{id}` | 404 | `null` |
| `POST /api/v1/fleets` | 403 | `{"message": "Active plan required"}` |
| `GET /api/v1/account` | 401 | `null` |

## Alcance y limitaciones

Las pruebas verifican el contrato y el comportamiento local; no certifican disponibilidad continua ni un despliegue. Los reportes y pagos son simulados. No hay consulta por placa a una autoridad peruana. El historial compara instantáneas de datos guardados. Las pruebas unitarias se complementan con el smoke relacional de PostgreSQL; el proveedor InMemory de las unitarias no sustituye esa prueba.
