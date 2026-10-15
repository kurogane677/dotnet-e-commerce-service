# E-Commerce Service (.NET 10 + PostgreSQL)

A modular, clean architecture E-Commerce platform built with **.NET 10 (ASP.NET Core)** and **PostgreSQL 17**, featuring JWT Bearer authentication, Role-Based Access Control (RBAC), multi-schema database design (`master`, `transaction`, `public`), automated audit logging, soft delete, and strict compile-time layer isolation.

---

## Tech Stack

- **Framework:** .NET 10 (`net10.0`), C# 13
- **ORM:** Entity Framework Core 10 (`Npgsql.EntityFrameworkCore.PostgreSQL`)
- **Database:** PostgreSQL 17 (multi-schema, `jsonb`, `tsvector`, GIN indexes, trigger-based audit logging)
- **Naming Convention:** `EFCore.NamingConventions` (PascalCase C# mapped to snake_case SQL)
- **Security:** JWT Bearer authentication (`System.IdentityModel.Tokens.Jwt`) + `BCrypt.Net-Next`
- **Documentation:** Scalar OpenAPI UI (`Scalar.AspNetCore`) at `/scalar/v1`
- **Testing:** xUnit + `Microsoft.AspNetCore.Mvc.Testing` + InMemory EF Core Provider

---

## Modular Solution Architecture

The solution uses a strict **Modular Layered Architecture** (`Ecommerce.slnx`) enforcing compile-time boundaries between layers:

```
ecommerce-dotnet-service/
├── Ecommerce.slnx
├── src/
│   ├── Ecommerce.Domain/         # Core Domain: Entities, Enums (Zero external dependencies)
│   ├── Ecommerce.Common/         # Generic primitives: BaseResponse<T>, Pagination, Filters, Middlewares
│   ├── Ecommerce.Application/    # UseCases, DTOs, Service Contracts & Implementations, Internal Repo Interfaces
│   ├── Ecommerce.Persistence/    # DatabaseContext, Fluent API Configurations, EF Migrations, Repo Implementations
│   └── Ecommerce.Api/            # HTTP Controllers, DI Bootstrapping, Pipeline, Scalar UI
├── tests/
│   └── Ecommerce.Tests/          # Architecture tests & end-to-end integration tests
└── Database.sql                  # PostgreSQL reference schema & trigger definitions
```

### Dependency Hierarchy & Compile-Time Guardrails

```
[Ecommerce.Api] (Controllers)
       │
       ▼ (Only references Service interfaces)
[Ecommerce.Application] (Services & DTOs)
       │
       ▼ (Internal repo interfaces & UnitOfWork)
[Ecommerce.Persistence] (Repositories & DbContext)
       │
       ▼
[Ecommerce.Domain] (Entities & Enums)
```

- **Controller Isolation:** Repository interfaces (`IAuthRepository`, `IUnitOfWork`) and `DatabaseContext` are marked `internal`. Only `Ecommerce.Persistence` can implement them via `[InternalsVisibleTo("Ecommerce.Persistence")]`. Controllers in `Ecommerce.Api` **cannot** inject or reference repositories directly (enforced by compiler error `CS0122`).
- **Transaction Safety:** Repositories do not execute `SaveChangesAsync()`. All commits are centralized through `IUnitOfWork` inside Application Services.
- **Unified Response & Error Handling:** Controller responses are automatically standardized to `BaseResponse<T>` via `ApiResponseWrapper`, and exceptions are mapped to HTTP status codes via `ExceptionHandler`.

---

## Entity & Database Overview

PostgreSQL schemas:
- **`master`:** `users`, `roles`, `user_roles`, `categories`, `products`, `product_images`, `product_reviews`, `addresses`, `oauth_accounts`, `email_verification_tokens`, `refresh_tokens`, `token_blacklists`.
- **`transaction`:** `orders`, `order_items`, `payments`, `cart_items`.
- **`public`:** `audit_log`, `__EFMigrationsHistory`.

| Table | Purpose |
|---|---|
| `users` | Core account record with nullable `password_hash` (supports SSO). Soft-deletable. |
| `oauth_accounts` | Linked SSO providers (Google, etc.) per user. |
| `addresses` | Shipping/billing addresses per user. |
| `roles` & `user_roles` | RBAC roles (`customer`, `seller`, `admin`). Many-to-many join. |
| `categories` | Product categories supporting hierarchical nesting via `parent_id`. |
| `products` | Core catalog with `attributes` (`jsonb`) and auto-generated `search_vector` (`tsvector`) for full-text search. GIN-indexed. |
| `cart_items` | Active shopping cart items per user. |
| `orders` & `order_items` | Financial transactions. Price snapshot (`unit_price`) preserved. **Never** deleted. |
| `payments` | Payment transaction records per order. |
| `refresh_tokens` | Hashed JWT refresh tokens with rotation and device tracking. |
| `token_blacklist` | Revoked access tokens keyed by `jti`. |
| `audit_log` | Trigger-based before/after audit trail for insert/update/delete. |

---

## Getting Started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/)
- PostgreSQL 17 running on `localhost:5432`
- EF Core CLI tool:
  ```bash
  dotnet tool install --global dotnet-ef
  ```

### 1. Clone & Configuration

Update `src/Ecommerce.Api/appsettings.json` with your database credentials:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=dotnet_playground;Username=postgres;Password=postgres"
  },
  "Jwt": {
    "key": "YourSuperSecretKeyWithMinimumLengthRequirement12345!",
    "issuer": "Local",
    "audience": "Local",
    "expiresTime": 3600000
  }
}
```

### 2. Run Database Migrations

Apply EF Core migrations to create schemas and tables:

```bash
dotnet ef database update --project src/Ecommerce.Persistence --startup-project src/Ecommerce.Api
```

### 3. Build & Run Tests

Verify architecture constraints and integration tests:

```bash
# Build all projects in solution
dotnet build Ecommerce.slnx

# Execute test suite
dotnet test Ecommerce.slnx
```

### 4. Run the API

```bash
dotnet run --project src/Ecommerce.Api --urls http://127.0.0.1:5100
```

- **API Endpoints:** `http://127.0.0.1:5100/api/`
- **Scalar API Documentation:** `http://127.0.0.1:5100/scalar/v1`
- **OpenAPI Specification:** `http://127.0.0.1:5100/openapi/v1.json`

---

## Design Invariants to Remember

1. **Transactional Immutability:** Records in `orders`, `order_items`, and `payments` are never deleted (neither hard nor soft). Order cancellation is strictly a `status` transition.
2. **Soft Delete Transparency:** `HasQueryFilter(x => x.DeletedAt == null)` is applied globally for catalog and user entities.
3. **Atomic Stock Mutation:** Inventory updates must use atomic checks (`WHERE stock_qty >= @qty`) rather than read-then-write loops.
4. **No Direct DbContext in Controllers:** Controllers must depend only on Application Services.
