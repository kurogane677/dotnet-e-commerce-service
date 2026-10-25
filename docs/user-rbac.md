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

## Endpoint authorization matrix

| Endpoint | Anonymous | Customer | Seller | Admin |
|---|---:|---:|---:|---:|
| `GET /api/categories` | 200 | 200 | 200 | 200 |
| `GET /api/products` | 200 | 200 | 200 | 200 |
| `POST/PUT/DELETE /api/categories` | 401 | 403 | 403 | allowed |
| `POST/PUT/DELETE /api/products` | 401 | 403 | allowed | allowed |
| `GET /api/user/roles` | 401 | 403 | 403 | allowed |
| `POST /api/user/roles/users/{id}` | 401 | 403 | 403 | allowed |

Read endpoints explicitly use `[AllowAnonymous]`. Mutation endpoints use `AdminOnly` or `SellerOrAdmin`; bare `[Authorize]` is not sufficient for mutations.

## User flow

New registrations receive the seeded `CUSTOMER` role. Role assignment is restricted to administrators:

```http
POST /api/user/roles/users/{userId}?role=SELLER
Authorization: Bearer <admin-access-token>
```

The role service verifies:

The role service validates the role parameter before trimming/normalizing it, then verifies actor authorization, target user, role existence, and duplicate assignments.

Listing roles is restricted to administrators:

```http
GET /api/user/roles
Authorization: Bearer <admin...ken>
```

Response:

```json
[
  {
    "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "name": "ADMIN",
    "description": "Platform administrator"
  }
]
```

## Catalog protection

Catalog reads are public via `[AllowAnonymous]`. Catalog mutations use the specific policies above. Ownership checks remain application-service responsibilities; a role alone does not grant access to another user's resources.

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
Passed! - Failed: 0, Passed: 9, Skipped: 0, Total: 9
```

## Coverage

Integration tests cover:

- Anonymous catalog reads.
- Anonymous catalog mutation rejection (`401`).
- Anonymous role-assignment rejection (`401`).
- Authenticated insufficient-role rejection (`403`).
- Existing authentication and refresh-session behavior.

## Follow-up

- Add seller ownership filters after the seller/store model exists.
- Add admin role revoke endpoint with audit event.
- Add role-management audit records.
- Add dedicated admin integration fixture for successful role assignment.
