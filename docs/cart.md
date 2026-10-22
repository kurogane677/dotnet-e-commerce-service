## Cart

| Method | Path               | Request                        | Response |
|--------|--------------------|--------------------------------|----------|
| GET    | `/api/cart`        | –                              | `CartDto` (`items`, `totalAmount`) |
| POST   | `/api/cart/items`  | `{ "productId":"", "quantity":int }` | `201 Created` |
| PUT    | `/api/cart/items/{id}` | `{ "quantity":int }`           | `204 No Content` |
| DELETE | `/api/cart/items/{id}` | –                              | `204 No Content` |

- `CartDto`: `{ "id": "guid", "items": [{ "productId":"", "quantity":1, "unitPrice":0.0 }], "totalAmount":0.0 }`.
- Scoped to authenticated user.