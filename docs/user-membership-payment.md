# Payment & Membership Midtrans Architecture

## 1. Overview
Sistem pembayaran membedakan alur bisnis (Order barang vs Membership) secara scalable menggunakan **Strategy Pattern** / **Webhook Handlers** di balik satu gerbang masuk webhook terpusat.

Webhook notification Midtrans dan redirect callback browser diperlakukan secara tepat sesuai spesifikasi Midtrans:
- **Server-to-Server Notification (Webhook)**: Menggunakan method `POST` dengan validasi SHA-512 `signature_key`. Merupakan *source of truth* status pembayaran transaksi.
- **Frontend Redirect / Return URL**: Menggunakan method `GET` yang menerima query parameters dari browser saat user selesai membayar (`order_id`, `status_code`, `transaction_status`).

---

## 2. Webhook Architecture (Strategy Pattern)

Setiap notifikasi webhook diproses oleh pipeline:
1. Verifikasi SHA-512 Signature Key di level `PaymentService`.
2. Pencarian handler yang sesuai lewat abstraksi `IPaymentWebhookHandler`.
3. Handler mengeksekusi domain logic masing-masing secara terisolasi tanpa saling mempengaruhi.

### Interface Abstraksi
```csharp
public interface IPaymentWebhookHandler
{
    Task<bool> CanHandleAsync(MidtransNotificationDto notification, CancellationToken ct = default);
    Task<bool> HandleAsync(MidtransNotificationDto notification, CancellationToken ct = default);
}
```

### Handler Implementasi
1. **`OrderPaymentWebhookHandler`**:
   - Memproses pembayaran order belanja produk (`order_id` berformat UUID yang ada pada tabel `orders`).
   - Mengubah status pembayaran & order menjadi `PAID`, atau jika batal/kadaluarsa mengubah ke `CANCELLED` serta mengembalikan stok produk (restore inventory).
2. **`MembershipPaymentWebhookHandler`**:
   - Memproses pembayaran membership (`order_id` yang ada pada tabel `membership_payments`).
   - Mengubah status pembayaran membership menjadi `PAID`.
   - Mengaktifkan tier membership user atau memperpanjang masa aktif (`ExpiresAt`) jika perpanjangan / recurring.

---

## 3. Endpoints Specification

### A. Unified Payment Webhook (Midtrans Notification)
- **Route**: `POST /api/payments/webhook` (alias `POST /api/payments/midtrans/webhook`)
- **Auth**: `[AllowAnonymous]` (diverifikasi via SHA-512)
- **Request Body**:
```json
{
  "order_id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "status_code": "200",
  "gross_amount": "9.99",
  "signature_key": "SHA512(order_id + status_code + gross_amount + server_key)",
  "transaction_status": "settlement",
  "transaction_id": "trx-12345",
  "payment_type": "bank_transfer"
}
```
- **Response**: `200 OK`
```json
{
  "message": "Webhook processed successfully"
}
```

---

### B. Frontend Redirect Callback (Browser Return URL)
- **Route**: `GET /api/payments/callback`
- **Auth**: `[AllowAnonymous]`
- **Query Parameters**:
  - `order_id`: UUID transaksi / pesanan.
  - `status_code`: HTTP status code callback Midtrans (misal `200`).
  - `transaction_status`: Status transaksi (`settlement`, `pending`, `deny`, dll).
- **Response**: `200 OK`
```json
{
  "message": "Midtrans frontend redirect callback received",
  "orderId": "63f49f08-438d-4975-8b0f-55422ff18d1b",
  "statusCode": "200",
  "transactionStatus": "settlement"
}
```

---

### C. Initiate Membership Payment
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
    "snapToken": "snap-token-xyz",
    "redirectUrl": "https://app.sandbox.midtrans.com/snap/v2/vtweb/...",
    "createdAt": "2026-10-25T06:00:00Z"
  }
}
```

---

### D. Recurring Membership Payment
- **Route**: `POST /api/user/membership/recurring`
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
    "paymentId": "4ba96f75-6828-4673-c4fd-3d074f77bfb7",
    "tierId": "f2c8a2a2-2a22-4a22-8a22-222222222222",
    "tierName": "GOLD",
    "amount": 9.99,
    "status": "PENDING",
    "snapToken": "snap-token-recurring",
    "redirectUrl": "https://app.sandbox.midtrans.com/snap/v2/vtweb/...",
    "createdAt": "2026-10-25T06:30:00Z"
  }
}
```
- **Behavior**:
  - Memverifikasi keberadaan membership aktif yang sedang berjalan.
  - Menghasilkan payment token baru untuk periode perpanjangan.
  - Saat webhook Midtrans settlement diterima, masa aktif membership (`ExpiresAt`) ditambah 1 bulan dari tanggal berakhir sebelumnya.
