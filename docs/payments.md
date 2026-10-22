## Payments (Midtrans)

| Method | Path                          | Request                               | Response |
|--------|-------------------------------|--------------------------------------|----------|
| POST   | `/api/payments/midtrans`      | `{ "orderId":"", "amount":decimal }` | `{ "paymentUrl":"...", "transactionId":"..." }` |
| POST   | `/api/payments/webhook` (public) | Midtrans webhook payload (SHA‑512 signature) | `200 OK` (idempotent) |

- Signature header: `X-Midtrans-Signature` (SHA‑512).
- Key: `[REDACTED]`.
- Handles duplicate calls gracefully; idempotent based on transaction ID.