# External QR generation

FleetProof consumes the QuickChart QR API through `QuickChartQr` in the ASP.NET Core backend. The Vue application requests `GET /api/v1/payments/simulation-qr?purpose=consultation` or `purpose=subscription` with its Bearer session.

The backend sends a fixed marker (`FLEETPROOF_SIMULATION_NOT_PAYABLE:consultation` or `:subscription`) to `POST https://quickchart.io/qr`. It sends no plate, account identifier, amount, credentials or payment link. The response is validated as a PNG, limited to 128 KiB, translated into a data URL and cached for ten minutes. The HTTP timeout is six seconds.

The endpoint returns HTTP 200 with `provider`, `imageDataUrl` and `payable=false`; invalid purposes return 400, missing authentication returns 401 and provider errors return 503. The interface supports retry and does not permit confirmation before a QR is available. No local fallback is presented as external generation.

QuickChart generates an image only. Taypi payment confirmation and vehicle sources remain simulated. No money is collected. Subscription eligibility, capacity and the Fleet Management ACL remain unchanged.

Provider documentation: https://quickchart.io/documentation/qr-codes/
