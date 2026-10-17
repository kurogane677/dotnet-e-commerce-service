# User Address Management

Issue: [#16](https://github.com/warung-online-saya/dotnet-e-commerce-service/issues/16)  
Branch: `feat/user-addresses`

## Endpoints

All endpoints require JWT authentication and scope data to the authenticated user:

```http
GET /api/me/addresses
POST /api/me/addresses
PUT /api/me/addresses/{id}
DELETE /api/me/addresses/{id}
```

## Create/update payload

```json
{
  "label": "Home",
  "line1": "1 Main Street",
  "line2": "Unit 2",
  "city": "Jakarta",
  "state": "DKI Jakarta",
  "postalCode": "10110",
  "country": "Indonesia",
  "isDefault": true
}
```

Validation:

- `line1`, `city`, and `country` are required.
- Text values are trimmed before persistence.
- User ownership is enforced in repository queries.
- At most one address is default for each user; assigning a new default clears the previous default.

## Security

The user ID comes from `ClaimTypes.NameIdentifier` or fallback `sub` claim. No user ID is accepted from request body. A user cannot read, update, or delete another user's address by changing the route ID.

## Architecture

```text
AddressController
    -> IAddressService
    -> internal IAddressRepository
    -> internal DatabaseContext
    -> IUnitOfWork.SaveChangesAsync()
```

Repositories do not commit independently. Address DTOs stay in `Ecommerce.Application`; persistence implementation stays in `Ecommerce.Persistence`.

## Soft-delete decision

The current `Addresses` entity does not define `DeletedAt`, unlike profile/catalog entities. The initial slice performs ownership-checked deletion without inventing a schema change. Address snapshotting into orders remains pending until the checkout/order module is implemented.

## Verification

```bash
dotnet build Ecommerce.slnx
dotnet test Ecommerce.slnx --no-restore
```

Result:

```text
Passed! - Failed: 0, Passed: 14, Skipped: 0, Total: 14
```

Covered behavior:

- Anonymous address access returns `401`.
- Authenticated user creates and lists own address.
- Default-address behavior is handled in the service.
- Existing authentication, RBAC, catalog, profile, and session tests remain green.

## Follow-up

- Add order address snapshot when checkout is implemented.
- Add explicit active-order deletion guard.
- Add address soft-delete column if audit/history requires it.
- Add billing/shipping address type after checkout requirements stabilize.
