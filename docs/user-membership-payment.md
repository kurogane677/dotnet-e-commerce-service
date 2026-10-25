# Membership Payment Integration

## Overview
Alur aktivasi membership berbayar menggunakan Midtrans Snap transaction terpisah dari pembayaran belanja produk/order (`transaction.membership_payments`).

## Endpoints

### 1. Initiate Membership Payment
- **Route**: `POST /api/user/membership/pay`
- **Auth**: `Bearer` token (`[Authorize]`)
- **Request Body**:
```json
{
  "tierId": "f2c8a2a2-2a22-4a22-8a22-222222222222"
}
```
- **Response**: `200 OK`
```json
{
  "code": 200,
  "status": "success",
  "message": "Success",
  "data": {
    "paymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "tierId": "f2c8a2a2-2a22-4a22-8a22-222222222222",
    "tierName": "GOLD",
    "amount": 9.99,
    "status": "PENDING",
    "snapToken": "...",
    "redirectUrl": "https://app.sandbox.midtrans.com/snap/v2/vtweb/...",
    "createdAt": "2026-10-25T06:00:00Z"
  }
}
```

### 2. Midtrans Membership Webhook Callback
- **Route**: `POST /api/user/membership/webhook` (dan alias `POST /api/user/membership/midtrans/webhook`)
- **Auth**: `[AllowAnonymous]` (diverifikasi via Midtrans SHA512 signature hash)
- **Request Body**: Midtrans notification standard payload
```json
{
  "order_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status_code": "200",
  "gross_amount": "9.99",
  "signature_key": "...",
  "transaction_status": "settlement"
}
```
- **Behavior**:
  - Validasi SHA512 signature Midtrans.
  - Cari record `transaction.membership_payments` via `paymentId`.
  - Jika status settlement/capture: status payment menjadi `PAID`, `user_memberships` diaktifkan selama 1 bulan (`ExpiresAt = UtcNow.AddMonths(1)`).
  - Jika status expire/cancel/deny: status payment menjadi `EXPIRED` / `CANCELLED`.
- **Response**: `200 OK`
```json
{
  "message": "Membership webhook processed successfully"
}
```

## Database Schema
Tabel mandiri `transaction.membership_payments`:
- `id` (UUID PK)
- `user_id` (UUID FK ke `user.users`)
- `membership_tier_id` (UUID FK ke `master.membership_tiers`)
- `amount` (numeric(10,2))
- `method` (varchar, default `midtrans`)
- `status` (varchar, default `PENDING`)
- `transaction_ref` (varchar, snap token)
- `paid_at` (timestamp, nullable)
- `created_at`, `updated_at`, `deleted_at`
