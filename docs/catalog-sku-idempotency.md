# Product SKU and Create Idempotency

## Public lookup

```http
GET /api/products/sku/{sku}
```

- Anonymous.
- Exact lookup after `Trim().ToUpperInvariant()` normalization.
- Inactive and soft-deleted products are hidden.
- Missing SKU returns standard `404` response with `success: false`, `message`, and `traceId`.
- The existing ID endpoint remains available.

## Product creation

```http
POST /api/products
Idempotency-Key: <client-generated-key>
```

- `SellerOrAdmin` policy required.
- Manual SKU is trimmed and normalized to uppercase.
- Missing/blank SKU receives a generated value based on the first ten normalized name characters and the current Unix timestamp.
- Manual duplicate SKU returns `409 Conflict` using the standard error envelope.
- Repeating a request with the same `Idempotency-Key` returns the existing product instead of inserting another row.
- The key is optional for backward compatibility; clients requiring retry safety must send it.

## Persistence

- `master.products.sku` is non-null and unique.
- `master.products.idempotency_key` is nullable and unique.
- The migration backfills empty legacy SKUs before enforcing non-nullability.
- Product catalog remains in the `master` schema.

## Deferred

- A separate idempotency response table is not introduced. Product creation is the only current use case; add a generic table when multiple commands need replayed status/body responses.
- Provider/storage concerns are outside this slice.
