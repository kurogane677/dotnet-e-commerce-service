# Product Images API

Base path: `/api/products/{productId}/images`. Image listing is public. Mutations require `SellerOrAdmin`; service enforces product ownership unless actor is admin.

| Method | Path | Request | Result |
|---|---|---|---|
| GET | `/api/products/{productId}/images` | — | Image list |
| POST | `/api/products/{productId}/images` | `CreateProductImageRequest` JSON | `201 Created` |
| POST | `/api/products/{productId}/images/upload` | Multipart form | `201 Created` |
| PUT | `/api/products/{productId}/images/{imageId}` | `UpdateProductImageRequest` JSON | Updated image |
| DELETE | `/api/products/{productId}/images/{imageId}` | — | `204 No Content` |

Upload form fields: `file` (required, non-empty), `isPrimary` (optional boolean), `sortOrder` (optional integer). Server-side validation applies file size/type and image processing limits; client must handle 400 responses and should send supported image formats. API currently limits source image size to 1 MB and stores processed WebP.

JSON request/response properties are defined by `CreateProductImageRequest`, `UpdateProductImageRequest`, and image response DTO. See generated OpenAPI schema for exact fields.
