## Catalog

| Method | Path                     | Request | Response |
|--------|--------------------------|----------|----------|
| GET    | `/api/catalog/products`  | Query: `page`, `size`, `categoryId?` | Paged list of `ProductDto` |
| GET    | `/api/catalog/products/{id}` | – | `ProductDto` |
| GET    | `/api/catalog/categories` | – | List of `CategoryDto` |
| GET    | `/api/catalog/categories/{id}` | – | `CategoryDto` with child list |

### Models
- `ProductDto`: `{ "id": "guid", "sku": "string", "name": "string", "price": 0.0, "stockQty": 0, "isActive": true, "attributes": { "color":"", "material":"" } }`
- `CategoryDto`: `{ "id": "guid", "name": "string", "parentId": "guid?" }`