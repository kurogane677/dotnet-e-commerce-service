# User Membership

Issue: [#14](https://github.com/warung-online-saya/dotnet-e-commerce-service/issues/14)  
Branch: `feat/user-membership`

## Endpoints

```http
GET /api/user/membership
POST /api/user/membership
POST /api/user/membership/suspend
```

All endpoints require JWT authentication.

## Membership model

- `membership_tiers`: reusable tier definitions and benefit JSON.
- `user_memberships`: user membership history, status, start, and expiry.
- Current implementation uses one-month membership periods.
- Membership history remains persisted when a user activates a higher tier.
- Active memberships expire lazily when read after `ExpiresAt`.

## Tier activation

```json
{
  "tierId": "tier-uuid"
}
```

Rules:

- Tier must exist and be active.
- Current equal-or-higher active membership cannot be downgraded.
- Existing active membership becomes `EXPIRED` when replaced.
- New membership starts immediately and expires one month later.

## Status

Supported statuses:

- `ACTIVE`
- `EXPIRED`
- `SUSPENDED`

Suspended memberships do not qualify as active benefits.

## Architecture

```text
MembershipController
    -> IMembershipService
    -> internal IMembershipRepository
    -> internal DatabaseContext
    -> IUnitOfWork.SaveChangesAsync()
```

Controllers never access persistence directly. Membership rules stay in Application; EF Core implementation stays in Persistence.

## Database migration

Generated migration:

```text
src/Ecommerce.Persistence/Migrations/*_AddMembershipSystem.cs
```

Apply:

```bash
dotnet ef database update \
  --project src/Ecommerce.Persistence \
  --startup-project src/Ecommerce.Api
```

## Database schema

Membership tables live in the `master` schema:

- `master.membership_tiers`
- `master.user_memberships`

Seed tiers are `SILVER`, `GOLD`, and `PLATINUM`. Membership activation uses their stable seeded UUIDs.

## Review fixes

- Fluent API configuration now explicitly targets `master`.
- Seed tiers make activation usable on a fresh database.
- Current membership queries include suspended memberships.
- Integration tests cover activation and suspension visibility.

## Verification

```bash
dotnet build Ecommerce.slnx
dotnet test Ecommerce.slnx --no-restore
```

Result:

```text
Passed! - Failed: 0, Passed: 20, Skipped: 0, Total: 20
```

## Deferred work

- Admin tier CRUD and role-protected tier management.
- Payment-backed membership activation.
- Membership events for notifications.
- Voucher/discount policy integration.
- Loyalty point ledger and refund handling.
- Concurrency tests for simultaneous tier activation.
