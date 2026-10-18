# User Profile Management

Issue: [#15](https://github.com/warung-online-saya/dotnet-e-commerce-service/issues/15)  
Branch: `feat/user-profile`

## Endpoints

All endpoints require a valid JWT and operate only on the authenticated user from the token.

```http
GET /api/user/current
PUT /api/user/current
PUT /api/user/security/password
DELETE /api/user/current
```

## Profile response

```json
{
  "data": {
    "id": "user-uuid",
    "fullName": "Updated User",
    "username": "username",
    "email": "user@example.com",
    "avatarUrl": "https://cdn.example/avatar.png",
    "emailVerified": false,
    "createdAt": "2026-10-16T00:00:00Z"
  }
}
```

`Password` is never returned.

## Update profile

```json
{
  "fullName": "Updated User",
  "username": "username",
  "email": "user@example.com",
  "avatarUrl": "https://cdn.example/avatar.png"
}
```

Rules:

- Full name: 2–200 characters.
- Username: 3–15 characters.
- Email: valid email format, max 150 characters.
- Avatar URL: max 500 characters.
- Email and username must remain unique.
- User ID comes from JWT claims, never from request body or route.

## Change password

```json
{
  "currentPassword": "CurrentPassword123!",
  "newPassword": "NewPassword123!"
}
```

The service verifies the current BCrypt hash before replacing it. New passwords are hashed before persistence.

## Delete account

`DELETE /api/user/current` performs a soft delete by setting `DeletedAt`. Normal EF Core query filters exclude the account afterward. Hard deletion is intentionally avoided because related order and audit history must remain intact.

## Architecture

```text
UserProfileController
        -> IUserProfileService
        -> internal IUserProfileRepository
        -> internal DatabaseContext
        -> IUnitOfWork.SaveChangesAsync()
```

- DTOs and service contract live in `Ecommerce.Application`.
- Repository implementation lives in `Ecommerce.Persistence`.
- Controller depends only on `IUserProfileService`.
- Repository never commits independently.

## Verification

```bash
dotnet build Ecommerce.slnx
dotnet test Ecommerce.slnx --no-restore
```

Result:

```text
Passed! - Failed: 0, Passed: 12, Skipped: 0, Total: 12
```

Covered behavior:

- Authenticated profile update.
- Anonymous profile rejection (`401`).
- Wrong current password rejection (`401`).
- Existing authentication, refresh, RBAC, and catalog authorization tests.

## Follow-up

- Add dedicated account restore endpoint for administrators.
- Add audit/domain events for profile changes and account deletion.
- Add email-change verification workflow.
- Add avatar storage validation and upload adapter.
