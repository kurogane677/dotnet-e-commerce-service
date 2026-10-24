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

## Request
No request body. Optional query parameters (paging, filtering) may be added later.

## Response

### MembershipResponse
```json
{
  "id": "guid",
  "userId": "guid",
  "tierId": "guid",
  "startedAt": "2026-10-24T00:00:00Z",
  "expiresAt": "2026-11-24T00:00:00Z",
  "status": "ACTIVE|EXPIRED|SUSPENDED"
}
```

### UserProfileResponse
```json
{
  "id": "guid",
  "username": "string",
  "email": "string",
  "firstName": "string",
  "lastName": "string",
  "createdAt": "2026-01-01T12:34:56Z",
  "roles": ["User","Admin"]
}
```
