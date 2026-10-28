# Cart API

Base path: `/api/cart`. All endpoints require JWT bearer authentication; cart data is scoped to authenticated user.

| Method | Path | Request | Result |
|---|---|---|---|
| GET | `/api/cart` | — | `CartSummaryResponse` |
| POST | `/api/cart/items` | `AddCartItemRequest` | `CartSummaryResponse` (`200 OK`) |
| PUT | `/api/cart/items/{id}` | `UpdateCartItemRequest` | `CartSummaryResponse` (`200 OK`) |
| DELETE | `/api/cart/items/{id}` | — | `204 No Content` |
| DELETE | `/api/cart` | — | `204 No Content` |

Add item: `{"productId":"<guid>","quantity":1}`. Update: `{"quantity":2}`.

Response contains `items` (`id`, `productId`, `productName`, `productSku`, `unitPrice`, `quantity`, `subtotal`, `availableStock`, `imageUrl`, `addedAt`), `totalQuantity`, and `totalAmount`. Prices reflect cart service response; checkout must revalidate stock and price.

Invalid input or unavailable product returns an API error; exact status depends on exception mapping.