## Authentication

| Method | Path                | Request                      | Response                         |
|--------|---------------------|------------------------------|----------------------------------|
| POST   | `/api/auth/login`   | `{ "email":"", "password":"" }` | `{ "accessToken":"...", "expiresIn":3600 }` |
| POST   | `/api/auth/refresh` | `{ "refreshToken":"..." }`    | `{ "accessToken":"...", "expiresIn":3600 }` |
| POST   | `/api/auth/register`| `{ "email":"", "password":"", "name":"" }` | `201 Created` (no body) |

> JWT bearer token required for all non‑public endpoints. `role` claim determines permissions (`admin`, `user`).