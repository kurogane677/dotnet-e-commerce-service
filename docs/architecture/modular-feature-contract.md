# Modular Feature Contract

Status: proposed architecture contract  
Target: `Ecommerce` .NET 10 modular monolith  
Scope: future User, Catalog, Order, Payment, Voucher, Loyalty, and supporting modules

## 1. Goal

Organize code by business module and submodule while preserving strict compile-time layer boundaries, independent team ownership, safe transactions, and a future extraction path to separate services.

## 2. Non-goals

- Do not split into microservices now.
- Do not create one project per small submodule.
- Do not move feature DTOs/entities into `Ecommerce.Common`.
- Do not permit controllers to access repositories or `DatabaseContext`.
- Do not create abstractions with one implementation unless they define a real boundary.

## 3. Project dependency contract

```text
Ecommerce.Api
├── Ecommerce.Common
├── Ecommerce.Application
└── Ecommerce.Bootstrapper
        ├── Ecommerce.Application
        └── Ecommerce.Persistence
                ├── Ecommerce.Application
                └── Ecommerce.Domain

Ecommerce.Application
├── Ecommerce.Common
└── Ecommerce.Domain
```

Required rules:

| Project | May reference | Must not reference |
|---|---|---|
| `Ecommerce.Domain` | No project | `Application`, `Persistence`, `Api` |
| `Ecommerce.Common` | Generic framework dependencies | Feature projects |
| `Ecommerce.Application` | `Domain`, `Common` | `Persistence`, `Api` |
| `Ecommerce.Persistence` | `Application`, `Domain` | `Api` |
| `Ecommerce.Bootstrapper` | `Application`, `Persistence` | Domain business logic |
| `Ecommerce.Api` | `Application`, `Common`, `Bootstrapper` | `Persistence` |

`Ecommerce.Bootstrapper` is the sole composition root for infrastructure registration. `Ecommerce.Api` calls `AddEcommerceModules(configuration)` and never calls `AddPersistenceModule` directly.

## 4. Folder contract

```text
src/
├── Ecommerce.Domain/
│   ├── Shared/
│   ├── User/
│   │   ├── Authentication/
│   │   ├── Authorization/
│   │   ├── Profile/
│   │   ├── Address/
│   │   ├── Membership/
│   │   └── Loyalty/
│   ├── Catalog/
│   │   ├── Product/
│   │   ├── Category/
│   │   └── Review/
│   ├── Order/
│   │   ├── Cart/
│   │   └── Checkout/
│   ├── Payment/
│   └── Voucher/
│
├── Ecommerce.Application/
│   ├── User/
│   │   ├── Authentication/
│   │   ├── Authorization/
│   │   ├── Profile/
│   │   ├── Address/
│   │   ├── Membership/
│   │   └── Loyalty/
│   ├── Catalog/
│   │   ├── Product/
│   │   ├── Category/
│   │   └── Review/
│   ├── Order/
│   │   ├── Cart/
│   │   └── Checkout/
│   ├── Payment/
│   │   ├── CreatePayment/
│   │   ├── Webhook/
│   │   └── Refund/
│   ├── Voucher/
│   │   ├── Campaign/
│   │   ├── Validation/
│   │   └── Redemption/
│   └── Repositories/
│
├── Ecommerce.Persistence/
│   ├── User/
│   ├── Catalog/
│   ├── Order/
│   ├── Payment/
│   ├── Voucher/
│   ├── Loyalty/
│   ├── Configurations/
│   ├── Migrations/
│   └── DatabaseContext.cs
│
├── Ecommerce.Api/
│   ├── User/
│   ├── Catalog/
│   ├── Order/
│   ├── Payment/
│   ├── Voucher/
│   └── Loyalty/
│
└── Ecommerce.Bootstrapper/
    └── BootstrapperModule.cs
```

A feature is a business module. A submodule owns one cohesive use-case group. Keep the same module name across layers so navigation is predictable:

```text
Application/Payment/Webhook
Persistence/Payment/Webhook
Api/Payment/Webhook
Domain/Payment
```

## 5. Module responsibilities

### User

```text
Authentication   register, login, refresh, logout, password reset, email verification
Authorization    roles, policies, role assignment
Profile          display name, avatar, safe profile fields
Address          shipping/billing addresses
Membership       membership tiers and user memberships
Loyalty          point ledger and balances
```

### Catalog

```text
Product          product lifecycle, price, stock boundary
Category         category hierarchy
Review           buyer reviews and moderation
```

### Order

```text
Cart             cart item lifecycle
Checkout         pricing orchestration, order creation, stock reservation
```

### Payment

```text
CreatePayment    provider abstraction and payment attempt
Webhook          signature verification and idempotent reconciliation
Refund           refund request and payment reversal
```

### Voucher

```text
Campaign         campaign/voucher administration
Validation       eligibility and stacking rules
Redemption       usage limits and order snapshot
```

### Loyalty

```text
EarnPoints       confirmed payment/order events
RedeemPoints    atomic point spend
PointHistory    immutable ledger read model
```

## 6. Cross-module communication

Direct dependencies between feature implementations are prohibited.

Allowed seams:

1. **Application orchestration service** for synchronous workflows.
2. **Public application contract** for a stable query/command boundary.
3. **Domain event** for side effects.
4. **Database foreign key** only for persistence integrity, not business calls.

Example checkout flow:

```text
CheckoutService
├── reads Product availability contract
├── asks Voucher validation contract
├── asks Payment creation contract
├── creates Order aggregate
└── publishes OrderPaid event
        ├── Loyalty handler earns points
        └── Inventory handler confirms stock mutation
```

`ProductService` must not call `PaymentService`. `PaymentService` must not call `VoucherRepository`. `CheckoutService` owns orchestration.

## 7. Layer contracts

### Domain

- Pure entities, value objects, enums, and domain events.
- No EF Core, ASP.NET Core, JWT, repository, or HTTP dependencies.
- Invariants belong here when they are domain rules.

### Application

- Feature DTOs.
- Public service contracts consumed by API.
- Service/use-case implementations.
- Internal repository contracts consumed by Persistence.
- Authorization and transaction orchestration.
- No `DbContext`, EF query, HTTP type, or PostgreSQL type.

### Persistence

- Internal repository implementations.
- `DatabaseContext` and explicit `IEntityTypeConfiguration<T>` mappings.
- EF migrations.
- PostgreSQL-specific queries and locks.
- Never expose `IQueryable` to controllers.
- Never call `SaveChangesAsync` inside repositories.

### API

- HTTP routing, binding, authentication metadata, and status codes.
- Controllers depend only on public Application contracts.
- No entity mutation, SQL, repository, or `DatabaseContext` usage.

### Bootstrapper

- DI wiring only.
- No business logic.
- No controller code.

### Common

Allowed:

```text
BaseResponse<T>
Pagination
PagedResult<T>
exception middleware
validation response mapping
shared result/error primitives
```

Forbidden:

```text
ProductDto
PaymentHelper
UserService
feature business rules
```

## 8. Transaction contract

- One application use case owns one transaction boundary.
- Repository methods mutate tracking state only.
- `IUnitOfWork.SaveChangesAsync()` commits.
- Delete must explicitly call repository `Delete(entity)` or set a deliberate soft-delete field before commit.
- Cross-module transaction orchestration belongs in Application, not Persistence.

## 9. Response contract

All non-204 responses use:

```json
{
  "success": true,
  "message": "Success",
  "data": {},
  "pagination": null,
  "traceId": null
}
```

Errors use:

```json
{
  "success": false,
  "message": "Validation failed",
  "errors": {
    "field": ["Field is invalid"]
  },
  "traceId": "request-trace-id"
}
```

Delete, logout, suspend, and similar empty operations return HTTP `204` with no body.

## 10. Database contract

- Every entity has an explicit configuration class.
- `master`: identity, user, catalog, membership definitions.
- `transaction`: orders, payments, vouchers redemption, loyalty ledger.
- `public`: audit and migration infrastructure.
- Every migration must be inspected for explicit `schema:` placement.
- Applied migrations are immutable; fix with a new migration.
- PostgreSQL-specific behavior stays in Persistence.

## 11. Testing contract

Every module must have:

1. Unit tests for service rules.
2. Integration tests for HTTP status and JSON shape.
3. Architecture tests for layer boundaries.
4. Persistence tests for schema-specific behavior where relevant.
5. Concurrency tests for stock, payment idempotency, voucher limits, and loyalty redemption.

Required boundary test:

```csharp
[Fact]
public void ApiAssembly_MustNotReferencePersistence()
{
    var references = typeof(Program).Assembly
        .GetReferencedAssemblies()
        .Select(x => x.Name)
        .ToList();

    Assert.DoesNotContain("Ecommerce.Persistence", references);
}
```

Coverage is a signal, not the only quality gate. Do not game the percentage with exclusions. Prioritize business invariants and failure paths.

## 12. Branching and ownership

```text
feat/user-profile
feat/user-addresses
feat/payment-webhook
feat/voucher-validation
feat/loyalty-ledger
chore/modular-feature-contract
fix/<bug-name>
```

Rules:

- One branch per coherent change.
- Branch from current `main`.
- One PR should update one module or one cross-cutting contract.
- Never include generated diagrams, scratch files, secrets, or unrelated changes.
- PR body must include architecture impact, migration impact, tests, and known warnings.

## 13. Extraction path

Start as modular monolith. Extract a module only when it has:

- stable contracts,
- independent ownership,
- clear data boundary,
- separate scaling/deployment need,
- operational justification.

Possible future extraction units:

```text
Payment Service
Catalog Service
Notification Service
Loyalty Service
```

Do not create microservices before these boundaries are real. A distributed monolith is not an architectural achievement.

## 14. Decision record

Adopt:

- Feature-first folders inside each layer.
- `Ecommerce.Bootstrapper` as composition root.
- Repository abstractions owned by Application.
- Repository implementations owned by Persistence.
- Explicit schema configuration.
- Application-owned transactions.
- Domain events for cross-module side effects.
- Modular monolith first; service extraction later.
