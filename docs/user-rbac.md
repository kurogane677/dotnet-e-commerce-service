# RBAC Authorization

Issue: [#6](https://github.com/warung-online-saya/dotnet-e-commerce-service/issues/6)  
Branch: `feat/user-rbac`

## Roles

The system uses many-to-many role assignment through `master.user_roles`:

- `CUSTOMER`: browse, purchase, and review products.
- `SELLER`: manage seller-owned listings and orders.
- `ADMIN`: platform-wide management.

A user may hold multiple roles. Do not replace `user_roles` with a single role column.

## Policies

Registered in `src/Ecommerce.Api/Program.cs`:

| Policy | Required role / identity |
|---|---|
| `AdminOnly` | `ADMIN` |
| `SellerOrAdmin` | `SELLER` or `ADMIN` |
| `Authenticated` | Any valid authenticated user |

JWT role claims use `ClaimTypes.Role`. ASP.NET Core `[Authorize(Roles = "...")]` and policy checks can therefore use the same token.

## User flow

New registrations receive the seeded `CUSTOMER` role. Role assignment is restricted to administrators:

```http
POST /api/roles/users/{userId}?role=SELLER
Authorization: Bearer <admin-access-token>
```

The role service verifies:

1. Actor exists.
2. Actor has `ADMIN`.
3. Target user exists.
4. Requested role exists.
5. Existing user-role pair is not duplicated.

## Catalog protection

Catalog endpoints now require authentication. Future mutation endpoints should use:

```csharp
[Authorize(Policy = "SellerOrAdmin")]
```

Admin-only operations should use:

```csharp
[Authorize(Policy = "AdminOnly")]
```

Ownership checks remain application-service responsibilities. A role alone does not grant access to another user's resources.

## Layer boundaries

- Controllers depend on public Application service contracts only.
- `IRoleRepository` is internal to Application/Persistence.
- `RoleRepository` is internal to Persistence.
- `DatabaseContext` remains internal.
- Mutations commit through `IUnitOfWork`.

## Database

Role seeds already exist in `RoleConfigurations` and are included in EF migrations. Migration generated for the RBAC model state:

```bash
dotnet ef migrations add AddRbacRolePolicies \
  --project src/Ecommerce.Persistence \
  --startup-project src/Ecommerce.Api \
  --output-dir Migrations
```

Apply it with:

```bash
dotnet ef database update \
  --project src/Ecommerce.Persistence \
  --startup-project src/Ecommerce.Api
```

## Verification

```bash
dotnet build Ecommerce.slnx
dotnet test Ecommerce.slnx --no-restore
```

Result:

```text
Passed! - Failed: 0, Passed: 5, Skipped: 0, Total: 5
```

## Follow-up

- Add explicit controller integration tests for 401 and 403 responses.
- Add seller ownership filters after seller/store model exists.
- Add admin role revoke endpoint with audit event.
- Add role-management audit records.
