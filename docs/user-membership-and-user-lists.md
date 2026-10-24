# User and membership list endpoints

## Endpoints

- `GET /api/user/membership/all` — authenticated users; returns all memberships.
- `GET /api/user/current/all` — `AdminOnly`; returns all users without password fields.

## Authorization

- Membership list requires `[Authorize]`.
- User list requires `[Authorize(Policy = "AdminOnly")]`.

## Database

No schema or migration changes. Queries use `AsNoTracking()` for read-only lists.

## Verification

- `dotnet build Ecommerce.slnx` — passed.
- `dotnet test Ecommerce.slnx` — 74 passed, 0 failed.
