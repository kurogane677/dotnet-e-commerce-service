# Checkout API

`POST /api/Checkout` requires JWT bearer authentication. Route casing follows controller route template; paths are case-insensitive in ASP.NET Core.

Request header: `Idempotency-Key` (recommended for safe retries).

Request body:
```json
{"shippingAddressId":null,"items":[{"productId":"<guid>","quantity":1}]}
```

`items` is optional. If omitted or null, checkout implementation uses the authenticated user's cart. `shippingAddressId` is optional.

Success: `200 OK`, `CheckoutOrderResponse`:
```json
{"id":"<guid>","userId":"<guid>","shippingAddressId":null,"status":"Pending","totalAmount":12.50,"items":[],"createdAt":"<date-time>"}
```

Each item contains `id`, `productId`, `productName`, `sku`, `quantity`, `unitPrice`, `subtotal`. Checkout snapshots price and atomically decrements stock; failures roll back checkout transaction. Idempotency key is scoped by service rules.

Errors: validation/business errors use API exception mapping; insufficient stock or invalid state can reject checkout. Consult response `code`/`message`, do not assume a fixed error body without checking deployment response contract.
