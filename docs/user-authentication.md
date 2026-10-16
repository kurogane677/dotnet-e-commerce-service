# Authentication & Session Management

Feature branch: `feat/user-authentication`  
Issue: [#5](https://github.com/warung-online-saya/dotnet-e-commerce-service/issues/5)  
Pull Request: [#21](https://github.com/warung-online-saya/dotnet-e-commerce-service/pull/21)

## Overview

Authentication now supports short-lived JWT access tokens and persisted refresh-token sessions. Raw refresh tokens are returned only to the client; the database stores only SHA-256 hashes.

Implemented in the modular layered architecture:

```text
Ecommerce.Api
    -> Ecommerce.Application
        -> Ecommerce.Persistence
            -> Ecommerce.Domain
```

Controllers depend only on `IAuthService`. Repository contracts, repository implementations, and `DatabaseContext` remain hidden behind internal assembly boundaries.

## Endpoints

### Register

```http
POST /api/auth/register
Content-Type: application/json
```

```json
{
  "fullName": "Test User",
  "username": "testuser",
  "email": "test@example.com",
  "password": "SecurePassword123!"
}
```

Behavior:

- Rejects duplicate email.
- Rejects duplicate username.
- Hashes password with BCrypt.
- Never stores the raw password.

### Login

```http
POST /api/auth/login
Content-Type: application/json
X-Device-Name: browser
```

```json
{
  "email": "test@example.com",
  "password": "SecurePassword123!"
}
```

Response shape:

```json
{
  "data": {
    "tokens": {
      "accessToken": "<jwt>",
      "refreshToken": "<opaque-token>",
      "accessTokenExpiresAt": "2026-10-16T10:15:00Z",
      "refreshTokenExpiresAt": "2026-11-15T10:00:00Z"
    },
    "username": "testuser",
    "email": "test@example.com"
  }
}
```

The access token contains:

- `sub`: user UUID.
- `unique_name`: username.
- `email`: user email.
- `jti`: unique access-token ID.
- `name`: user full name.
- issuer, audience, expiry, and signature.

### Refresh

```http
POST /api/auth/refresh
Content-Type: application/json
X-Device-Name: browser
```

```json
{
  "refreshToken": "<current-refresh-token>"
}
```

Behavior:

1. Hash submitted token with SHA-256.
2. Find matching database record.
3. Reject expired or revoked tokens.
4. Create a new access/refresh-token pair.
5. Mark current token revoked.
6. Link current token to replacement through `replaced_by_id`.

### Logout

```http
POST /api/auth/logout
Authorization: Bearer <access-token>
Content-Type: application/json
```

```json
{
  "refreshToken": "<current-refresh-token>"
}
```

Revokes the submitted refresh-token session. Repeating the request is safe.

### Logout all sessions

```http
POST /api/auth/logout-all
Authorization: Bearer <access-token>
```

Revokes all active refresh-token sessions for the authenticated user.

## Refresh-token security

### Storage

```text
client receives: raw random token
server stores:   SHA-256(raw token)
```

Refresh-token records include:

- `user_id`
- `token_hash`
- `device_name`
- `ip_address`
- `user_agent`
- `issued_at`
- `expires_at`
- `revoked_at`
- `replaced_by_id`
- `last_used_at`

### Rotation

A successful refresh invalidates the submitted token and creates a replacement. This limits replay after token use.

### Reuse detection

If a previously rotated token is submitted again, the service treats it as possible token theft and revokes all active sessions for that user.

## Database migration

Migration generated:

```text
src/Ecommerce.Persistence/Migrations/20261016095711_AddRefreshTokenSecurity.cs
```

The migration is metadata-only because the refresh-token table and required columns already existed in the baseline migration. Applying it records the current model state in `__EFMigrationsHistory`.

Apply migrations:

```bash
dotnet ef database update \
  --project src/Ecommerce.Persistence \
  --startup-project src/Ecommerce.Api
```

## Configuration

`src/Ecommerce.Api/appsettings.json` contains JWT settings for local development:

```json
{
  "Jwt": {
    "key": "<secret>",
    "issuer": "Local",
    "audience": "Local",
    "expiresTime": 3600000,
    "accessTokenMinutes": 15,
    "refreshTokenDays": 30
  }
}
```

Production requirements:

- Move JWT secret to environment variables or a secret manager.
- Do not commit real secrets to `appsettings.json`.
- Use HTTPS.
- Keep access-token lifetime short.
- Rotate signing keys under a controlled key-management process.

## Files changed

### Application

- `src/Ecommerce.Application/Services/AuthDtos.cs`
- `src/Ecommerce.Application/Services/ITokenService.cs`
- `src/Ecommerce.Application/Services/TokenService.cs`
- `src/Ecommerce.Application/Services/AuthService.cs`
- `src/Ecommerce.Application/Services/IAuthService.cs`
- `src/Ecommerce.Application/Repositories/IAuthRepository.cs`
- `src/Ecommerce.Application/Settings/JwtSetting.cs`
- `src/Ecommerce.Application/ApplicationModule.cs`

### Persistence

- `src/Ecommerce.Persistence/Repositories/AuthRepository.cs`
- `src/Ecommerce.Persistence/PersistenceModule.cs`
- `src/Ecommerce.Persistence/Migrations/20261016095711_AddRefreshTokenSecurity.cs`
- `src/Ecommerce.Persistence/Migrations/20261016095711_AddRefreshTokenSecurity.Designer.cs`
- `src/Ecommerce.Persistence/Migrations/DatabaseContextModelSnapshot.cs`

### API

- `src/Ecommerce.Api/Controllers/AuthController.cs`

### Tests

- `tests/Ecommerce.Tests/AuthIntegrationTests.cs`

## Verification

```bash
dotnet build Ecommerce.slnx
dotnet test Ecommerce.slnx --no-restore
```

Result:

```text
Passed! - Failed: 0, Passed: 3, Skipped: 0, Total: 3
```

Database migration was applied successfully to local PostgreSQL after starting the `procurement-db` container.

## Deferred work

These issue #5 items remain follow-up work and are not included in this slice:

- Email verification.
- Password reset.
- OAuth/SSO provider integration.
- Access-token blacklist enforcement using `jti`.
- Automated refresh-rotation and reuse-detection integration tests.
