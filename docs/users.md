## Users & Addresses

| Method | Path                              | Request (JSON)                     | Response |
|--------|-----------------------------------|------------------------------------|----------|
| GET    | `/api/user/me`                    | –                                  | User DTO |
| GET    | `/api/user/address/{id}`          | –                                  | Address DTO |
| POST   | `/api/user/address`               | Address DTO                        | `201 Created` (Location header) |
| PUT    | `/api/user/address/{id}`          | Address DTO                        | `204 No Content` |
| DELETE | `/api/user/address/{id}`          | –                                  | `204 No Content` |

- `Address DTO`: `{ "street":"", "city":"", "postalCode":"", "country":"" }`.
- Authenticated user scoped; no cross‑user access.