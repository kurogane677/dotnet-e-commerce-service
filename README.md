# E-Commerce Database Schema

A PostgreSQL schema for a simple e-commerce platform, with SSO login, JWT-based
sessions, role-based access control, soft delete, and full audit logging.
Includes both raw SQL (`ecommerce_schema.sql`) and an EF Core 10 implementation
(.NET) that maps to it.

## Tech stack

- **PostgreSQL** (uses `jsonb`, `tsvector`, `inet`, GIN indexes, triggers — Postgres-specific features)
- **.NET 10 / EF Core 10** with `Npgsql.EntityFrameworkCore.PostgreSQL`
- **EFCore.NamingConventions** to map PascalCase C# to snake_case SQL
- Primary keys are **GUID** (`uuid`, generated via `gen_random_uuid()`), except `audit_log.id` (bigint) and `token_blacklist.jti` (string, natural key)

## Entity overview

| Table | Purpose |
|---|---|
| `users` | Core account record. Nullable `password_hash` (SSO-only accounts allowed). Soft-deletable. |
| `oauth_accounts` | Linked SSO providers (Google, etc.) per user. A user can link more than one. |
| `email_verification_tokens` | Single-use tokens for verifying `users.email`. |
| `addresses` | Shipping/billing addresses, many per user. |
| `roles` | RBAC roles: `customer`, `seller`, `admin` (seeded). |
| `user_roles` | Many-to-many join between `users` and `roles`. Composite PK. |
| `categories` | Product categories, self-referencing for nesting. Soft-deletable. |
| `products` | Core catalog. `attributes` (jsonb) for flexible specs, `search_vector` (generated tsvector) for full-text search. Soft-deletable. |
| `product_images` | Images per product. |
| `cart_items` | Active shopping cart, one row per user/product pair. |
| `orders` | Order header: status, total, shipping address. **Never** soft-deleted — cancellation is a status change. |
| `order_items` | Line items with a price snapshot (`unit_price`) so historical orders stay accurate if the product price later changes. |
| `payments` | Payment attempts/records per order. |
| `refresh_tokens` | Stored, hashed JWT refresh tokens. Supports device tracking and rotation (`replaced_by_id`). |
| `token_blacklist` | Revoked-but-not-yet-expired JWT access tokens, keyed by `jti`. |
| `reviews` | Product reviews (1–5 rating). Soft-deletable (moderation takedown). |
| `audit_log` | Generic before/after change log, populated by DB triggers — not written to by the app. |

## Key design decisions

**Soft delete** is applied only where "deleting" is a real product action:
`users`, `categories`, `products`, `reviews`. Transactional records
(`orders`, `order_items`, `payments`) are never deleted, soft or hard — a
cancelled order is a `status` change, since financial history must persist.
EF Core enforces this automatically via `HasQueryFilter(x => x.DeletedAt == null)`,
so normal queries transparently exclude deleted rows.

**Audit log** is trigger-based, not application-based, so it can't be bypassed
by forgetting to log a change in some code path. A single generic
`fn_audit_trigger()` handles any table with a plain `id` column
(`users`, `products`, `orders`, `payments`, `roles`); `user_roles` has its own
variant (`fn_audit_user_roles_trigger()`) since it has a composite key —
audit rows for it are keyed by `user_id`, since "who gained/lost what role" is
the security-relevant fact.

**SSO + email verification**: `oauth_accounts` is a separate table (not a
column on `users`) so one user can link multiple providers.
`provider_user_id` is unique per `provider` (Google's `sub` claim, etc.).
`password_hash` is nullable for SSO-only accounts.

**JWT sessions**: access tokens are short-lived and stateless — never stored.
Only refresh tokens are persisted (as a hash, never raw), enabling remote
logout, rotation, and per-device session tracking. `token_blacklist` covers
the one gap in stateless JWTs: revoking an access token before its natural
expiry (password change, ban, "log out everywhere").

**RBAC**: `roles` + `user_roles` (many-to-many) rather than a single `role`
column, so a user can hold multiple roles (e.g. `customer` + `seller`)
without a schema change.

**Full-text & flexible search**: `products.search_vector` is a `GENERATED
ALWAYS ... STORED` tsvector combining name (weight A) and description
(weight B), auto-updated by Postgres itself. `products.attributes` (jsonb)
holds free-form specs (color, size, etc.) queryable via `@>`. Both are
GIN-indexed.

## GIN indexes

| Index | On | Enables |
|---|---|---|
| `idx_products_search_vector` | `products.search_vector` | `WHERE search_vector @@ to_tsquery(...)` full-text search |
| `idx_products_attributes` | `products.attributes` | `WHERE attributes @> '{"color":"red"}'` |
| `idx_audit_log_data` | `audit_log.old_data, new_data` | Searching audit history by field-level change |
| *(optional, commented out)* `idx_products_name_trgm` | `products.name` | Typo-tolerant `ILIKE` search, requires `pg_trgm` |

## Project structure (.NET)

```
ECommerce/
├── ECommerce.csproj
├── Models/
│   └── Entities.cs              # All entity classes (Guid PKs, no default-value initializers)
├── Data/
│   ├── ApplicationDbContext.cs  # Fluent API config, query filters, seed data
│   └── DesignTimeDbContextFactory.cs
└── Migrations/
    └── ..._InitialCreate.cs
```

## Setup

```bash
dotnet restore
dotnet ef migrations add InitialCreate
dotnet ef database update
```

Connection string (update in `DesignTimeDbContextFactory.cs` and your
`appsettings.json`):

```
Host=localhost;Port=5432;Database=ecommerce;Username=postgres;Password=postgres
```

## Gotchas to remember

- **Seed data (`HasData`) needs static, hardcoded values** for every
  required property (`Id`, `CreatedAt`, etc.) — no `Guid.NewGuid()`,
  no `DateTime.UtcNow`. Seed rows are baked into the migration as literal
  SQL at design time, not generated at runtime.
- **`gen_random_uuid()` defaults only apply to real runtime inserts**
  (via `SaveChangesAsync()`), never to seeded rows.
- **Never set `Id` in application code** — leave it as `Guid.Empty` (the
  default) when constructing a new entity; Postgres generates it and EF
  reads it back via `RETURNING id`.
- The `PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning`
  is expected and intentionally suppressed — soft-deleting a user should
  not hide their historical orders/tokens.
- `UseSnakeCaseNamingConvention()` must be applied everywhere
  `DbContextOptions` are built (both `DesignTimeDbContextFactory` and
  `Program.cs`'s `AddDbContext`), or migrations and runtime will disagree
  on column names.