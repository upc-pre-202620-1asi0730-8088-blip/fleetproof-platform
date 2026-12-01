# Vehicle catalog integration

The authenticated `/app/catalog` view consumes FleetProof's own API. The backend translates NHTSA vPIC fields into `{ provider, retrievedAt, items: [{ id, name }] }`. It exposes `GET /api/v1/vehicle-catalog/makes` and `GET /api/v1/vehicle-catalog/models?make=Honda`.

The make list contains manufacturers associated with passenger cars. The model list is the provider's broader catalog for the selected make and can include other vehicle types. It does not provide Peruvian registration, fines, ownership or legal-risk information, and it does not write catalog results into a vehicle's risk or owner. Registration and existing records remain usable when the external provider is unavailable.

The backend uses a fixed HTTPS provider origin, six-second deadline, 30-minute cache, serialized upstream calls and a request limit. Invalid makes return 400, missing authentication 401 and unavailable/malformed provider data 503. The UI exposes retry, loading and empty states in ES/EN. No provider API key or schema migration is required.

Official provider documentation: https://vpic.nhtsa.dot.gov/api/

Run the API locally with PostgreSQL, then use `VITE_FLEETPROOF_API_URL=http://127.0.0.1:5081/api/v1` and `VITE_AUTH_MODE=real` for Vue. Do not connect automated write tests to production. Test Honda and an unknown make, ES/EN and a narrow viewport. Unit tests use controlled responses; real provider availability is checked separately.
