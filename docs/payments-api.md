# Payments API

Payments are Midtrans-backed. Customer endpoints require JWT bearer authentication; webhook endpoints are anonymous and must be called by Midtrans.

| Method | Path | Auth | Result |
|---|---|---|---|
| POST | `/api/orders/{orderId}/payments` | JWT | Payment initiation response |
| GET | `/api/orders/{orderId}/payments` | JWT | Order payment response/list |
| POST | `/api/payments/webhook` | Public webhook | `200 OK` |
| POST | `/api/payments/midtrans/webhook` | Public webhook | `200 OK` |

Initiate request shape is `InitiatePaymentRequest`; see response from API/OpenAPI for current fields. The service uses authenticated actor ID and role to authorize access to the order. Do not send `orderId` in body; it is the route parameter.

Webhook body is Midtrans notification DTO. Webhook signature is validated server-side; never expose server key or credentials to browser code. Duplicate notifications are handled idempotently.

Payment URLs and transaction details come from initiation response. Treat payment URL as untrusted external navigation and open it only in expected browser flow.
