# Catalog API

Base URL: `/api`. Product/category reads are public. Product create/update/delete require `SellerOrAdmin`; category mutations require `AdminOnly`.

## Products

| Method | Path | Auth | Result |
|---|---|---|---|
| GET | `/api/products` | Public | `ProductResponse[]` page result |
| GET | `/api/products/{id}` | Public | `ProductResponse` |
| GET | `/api/products/sku/{sku}` | Public | `ProductResponse` |
| POST | `/api/products` | Seller/Admin | `ProductResponse` |
| PUT | `/api/products/{id}` | Seller/Admin | `ProductResponse` |
| DELETE | `/api/products/{id}` | Seller/Admin | `204 No Content` |

GET query parameters: `Search`, `CategoryId`, `MinPrice`, `MaxPrice`, `Page` (default 1), `Limit` (default 20).

Create request:
```json
{"categoryId":null,"name":"Example","description":null,"price":12.50,"sku":"SKU-1","stockQty":5,"attributesJson":"{\"color\":\"blue\"}"}
```

`sku` may be omitted; server generates one. For create, send `Idempotency-Key` to enable replay-safe retry. Response is `200 OK` with `ProductResponse` (controller does not return 201).

Update request adds `isActive`:
```json
{"categoryId":null,"name":"Example","description":null,"price":12.50,"sku":"SKU-1","stockQty":5,"isActive":true,"attributesJson":null}
```

`ProductResponse`: `id`, `categoryId`, `name`, `description`, `price`, `sku`, `stockQty`, `isActive`, `attributesJson`, `images`.

## Categories

| Method | Path | Auth | Result |
|---|---|---|---|
| GET | `/api/categories` | Public | `CategoryResponse[]` |
| POST | `/api/categories` | Admin | `CategoryResponse` |
| PUT | `/api/categories/{id}` | Admin | `CategoryResponse` |
| DELETE | `/api/categories/{id}` | Admin | `204 No Content` |

Create/update body: `{"name":"Category","parentId":null}`. Name length 2–100 characters. `parentId` may be null.

`CategoryResponse`: `id`, `name`, `parentId`.

Errors use standard API error handling: validation errors generally return 400; missing products return 404. Product creation can return 409 for idempotency conflicts.