# API Specs – User & Membership List Endpoints

## Overview
Read‑only endpoints exposing system data for authorized callers.

| Method | Path | Auth | Request | Response |
|--------|------|------|---------|----------|
| GET | `/api/user/membership/all` | `Bearer` token | – | `MembershipResponse[]` (list of all memberships) |
| GET | `/api/user/current/all` | `Bearer` token + `AdminOnly` policy | – | `UserProfileResponse[]` (list of all user profiles, password omitted) |

## Authorization
- Membership list: `[Authorize]` – any authenticated user.
- User list: `[Authorize(Policy = "AdminOnly")]` – admin role required.

## Rate limiting
Global 10 req/s, per‑endpoint 5 req/s via `PartitionedRateLimiter` (already configured in `Program.cs`).

## Response schemas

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
  "roles": ["User", "Admin"]
}
```

## Verification
- `dotnet build Ecommerce.slnx` – succeeded.
- `dotnet test Ecommerce.slnx` – 74 passed, 0 failed.

## References
- `src/Ecommerce.Api/User/MembershipController.cs`
- `src/Ecommerce.Api/User/UserProfileController.cs`
- `docs/user-membership-and-user-lists.md` (summary)
