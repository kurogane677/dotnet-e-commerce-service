# Product SKU and Create Idempotency

## Public lookup

```http
GET /api/products/sku/{sku}
```

- Anonymous, exact lookup after `Trim().ToUpperInvariant()`.
- Inactive and soft-deleted products are hidden.
- Missing SKU uses standard `404` envelope with `success: false`, `message`, and `traceId`.
- The existing ID endpoint remains available.

## Product creation

```http
POST /api/products
Idempotency-Key: <client-generated-key>
```

- `SellerOrAdmin` required.
- Idempotency keys are scoped to authenticated seller/admin actor.
- First request stores a deterministic SHA-256 request fingerprint.
- Same actor + same key + same payload replays the original product.
- Same actor + same key + different payload returns `409 Conflict`.
- Different actors may reuse the same key.
- Manual SKU is trimmed and normalized uppercase.
- Blank SKU gets generated from normalized product name, timestamp, and collision-safe entity suffix.
- Duplicate SKU returns standardized `409 Conflict`.

## Persistence

- `master.products.sku` is non-null and unique.
- Idempotency actor, key, and fingerprint are persisted.
- Unique idempotency index is scoped to `(idempotency_actor_id, idempotency_key)`.
- Legacy blank SKUs are backfilled with a product-ID suffix before non-null enforcement.
- Product catalog remains in `master`.

## Deferred

A generic idempotency response table is deferred until multiple commands need replayed status/body responses. Product creation currently replays the durable product resource.
