## Checkout & Orders

| Method | Path               | Request                             | Response |
|--------|--------------------|-------------------------------------|----------|
| POST   | `/api/checkout`    | `{ "cartId":"", "addressId":"", "paymentMethod":"midtrans" }` | `OrderDto` (`orderId`, `status`, `total`) |
| GET    | `/api/orders/{id}` | –                                   | `OrderDto` (`status`, `items`, `paymentInfo`) |
| GET    | `/api/orders`      | Query: `page`, `size`, `status?`   | Paged list of `OrderDto` |

- Atomic stock decrement occurs at checkout.
- Rollback on failure.