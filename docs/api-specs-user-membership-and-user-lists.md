# API Specs – User & Membership List Endpoints

## Overview
Read‑only endpoints exposing system data for authorized callers.

| Method | Path | Auth | Request | Response |
|--------|------|------|---------|----------|
| GET | `/api/user/membership/tiers` | `Bearer` token | – | Active `MembershipTierResponse[]` for client membership listing |
| GET | `/api/user/membership/all` | `Bearer` token | – | `MembershipResponse[]` (all user membership records) |
| GET | `/api/user/current/all` | `Bearer` token + `AdminOnly` policy | – | `UserProfileResponse[]` (all user profiles; password omitted) |

### MembershipTierResponse
```json
{
  "id": "guid",
  "name": "Gold",
  "description": "string",
  "rank": 2,
  "monthlyPrice": 0.0,
  "benefitsJson": "string",
  "isActive": true
}
```

The `/tiers` endpoint returns only records where `master.membership_tiers.is_active = true`, ordered by `rank` ascending. `isActive` remains included in response.

## Authorization
- Membership record list (`/membership/all`): `[Authorize(Policy = "AdminOnly")]` – admin role required; exposes records across users.
- Membership tier list (`/membership/tiers`): `[Authorize]` – any authenticated user; only active tiers returned.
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
