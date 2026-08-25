# Regional Infrastructure Intelligence Demo API

A fictional, non-production ASP.NET Core 8 technical assessment demonstrating secure user accounts and reliable role/permission enforcement. The solution uses Clean Architecture, SOLID-oriented services, the Repository pattern, EF Core, SQLite, JWT access tokens, rotating refresh tokens, Swagger, tests, and Docker.

## Assessment traceability

| Requested capability | Implementation |
|---|---|
| Administrator user registration | `POST /api/users`, protected by `ManageUsers` |
| Login and logout | `POST /api/auth/login` and `POST /api/auth/logout` |
| Secure password hashing | ASP.NET Core `PasswordHasher<TUser>` |
| Access and refresh tokens | Signed JWTs plus hashed, rotating opaque refresh tokens |
| View/update own profile | `GET` and `PUT /api/profile` |
| Activate/deactivate accounts | `PATCH /api/users/{id}/status` |
| Assign/remove roles | `POST` and `DELETE /api/users/{id}/roles` |
| Protected permission checks | Database-backed authorization policies under `/api/permissions-demo` |
| Password-reset simulation | Forgot/reset endpoints; simulated token exposed only in Development |
| Authentication event logging | Login, logout, refresh, reset, registration, account and role events |
| Pagination/filtering/search | `GET /api/users` with page, page size, search, role and status filters |
| Validation/error responses | Data annotations plus RFC 7807 `ProblemDetails` responses |
| API documentation | OpenAPI/Swagger UI in Development |
| Fictional accounts | Four optional `example.test` accounts seeded from configuration |
| Automated tests | Unit and SQLite-backed integration test projects |
| Docker setup | Multi-stage `Dockerfile` and Docker Compose with persistent SQLite volume |

All controllers are authenticated by default through a fallback policy. Only endpoints explicitly marked `AllowAnonymous` can be accessed without a validated JWT.

## Architecture

- **Domain** — entities, enums, repository contracts and unit-of-work contract. No dependency on EF Core or ASP.NET Core.
- **Application** — request/response models and use-case services. Depends only on Domain and small abstractions such as `ITokenService` and `IPasswordHasher`.
- **Infrastructure** — EF Core SQLite persistence, repository implementations, password hashing and JWT/token implementation.
- **API** — controllers, HTTP concerns, authorization handlers, rate limiting, ProblemDetails error handling, Swagger and composition root.
- **Tests** — unit and API integration tests.

The Repository pattern is intentionally explicit for the assessment even though EF Core already provides repository/unit-of-work-like behaviour. Application services depend on repository interfaces, not on `DbContext`.

## Roles and permissions

| Capability | Administrator | Developer | Data reviewer | Read-only viewer |
|---|---:|---:|---:|---:|
| Login / logout / own profile | Yes | Yes | Yes | Yes |
| Read permission demo | Yes | Yes | Yes | Yes |
| Developer permission demo | Yes | Yes | No | No |
| Data-review permission demo | Yes | No | Yes | No |
| Search/list users | Yes | No | Yes | No |
| Register users | Yes | No | No | No |
| Activate/deactivate users | Yes | No | No | No |
| Assign/remove roles | Yes | No | No | No |
| Authentication audit events | Yes | No | No | No |

Permission policies query the database for the account's **current role and active status**. Role removal or account deactivation therefore affects protected endpoints immediately and does not rely solely on potentially stale JWT role claims.

## Security choices

- Passwords use ASP.NET Core `PasswordHasher<TUser>` (PBKDF2-based and versioned by the framework); plaintext passwords are never stored.
- Access tokens are short lived (15 minutes by default).
- Refresh tokens are cryptographically random opaque values. Only SHA-256 hashes are stored in SQLite.
- Refresh tokens rotate on use. The old token is revoked and linked to the replacement hash.
- Password-reset tokens are random, hashed in storage, single-use and time limited.
- Password reset revokes all outstanding refresh tokens for that user.
- Login and password-reset endpoints are rate limited.
- Login failure is deliberately generic so callers cannot distinguish unknown email, invalid password, or inactive account.
- Forgot-password returns the same public message whether the account exists or not. In Development only, the simulated reset token is returned so the exercise can be tested without email delivery.
- Authentication events never log passwords or raw access/refresh/reset tokens. Administrator-created accounts are recorded without logging their passwords.
- JWT signing key and demo account password come from environment/configuration, not source code.
- Account deactivation revokes refresh tokens and current database-backed authorization checks deny existing access tokens immediately.
- API validation errors and application errors use standardized RFC 7807-style ProblemDetails responses.

## Demo accounts

When `DemoAccounts:Enabled=true`, startup creates these fictional accounts if they do not already exist:

- `admin@example.test` — Administrator
- `developer@example.test` — Developer
- `reviewer@example.test` — DataReviewer
- `viewer@example.test` — Viewer

All demo accounts use the password supplied via `DEMO_ACCOUNT_PASSWORD`; no demo password is committed to the repository.

## Run with Docker

1. Copy `.env.example` to `.env`.
2. Set a random `JWT_SIGNING_KEY` of at least 32 characters and a strong `DEMO_ACCOUNT_PASSWORD`.
3. Run:

```bash
docker compose up --build
```

Swagger UI: `http://localhost:8080/swagger`

SQLite is persisted in a named Docker volume.

## Run with the .NET SDK

Requires .NET 8 SDK.

Set secrets before running. Example for Bash:

```bash
export Jwt__SigningKey='replace-this-with-your-own-random-32-plus-character-key'
export DEMO_ACCOUNT_PASSWORD='replace-this-with-your-own-strong-demo-password'
dotnet run --project src/SecureUserManagement.Api
```

For PowerShell:

```powershell
$env:Jwt__SigningKey = 'replace-this-with-your-own-random-32-plus-character-key'
$env:DEMO_ACCOUNT_PASSWORD = 'replace-this-with-your-own-strong-demo-password'
dotnet run --project src/SecureUserManagement.Api
```

## Database migrations

`DatabaseInitializer` executes `Database.MigrateAsync()` during application startup, then seeds roles and optional demo accounts. This makes local assessment setup one-command and repeatable.

In production, automatic migration from every API instance would normally be replaced with a controlled deployment/migration step to avoid concurrent migration risk and to improve operational control.

Create a future migration with:

```bash
dotnet ef migrations add MigrationName   --project src/SecureUserManagement.Infrastructure   --startup-project src/SecureUserManagement.Api   --output-dir Persistence/Migrations
```

## Main endpoints

### Authentication

- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `POST /api/auth/logout`
- `POST /api/auth/forgot-password`
- `POST /api/auth/reset-password`

### Own profile

- `GET /api/profile`
- `PUT /api/profile`

### User administration / review

- `POST /api/users` — Administrator
- `GET /api/users?page=1&pageSize=20&search=demo&role=Developer&isActive=true` — Administrator or DataReviewer
- `GET /api/users/{id}` — Administrator or DataReviewer
- `PATCH /api/users/{id}/status` — Administrator
- `POST /api/users/{id}/roles` — Administrator
- `DELETE /api/users/{id}/roles/{role}` — Administrator

### Audit and permission demonstration

- `GET /api/audit/authentication-events` — Administrator
- `GET /api/permissions-demo/developer`
- `GET /api/permissions-demo/review`
- `GET /api/permissions-demo/read`

## Example login

```json
{
  "email": "admin@example.test",
  "password": "<value of DEMO_ACCOUNT_PASSWORD>"
}
```

Use the returned access token in Swagger's **Authorize** dialog. The raw refresh token is returned only to the client and its hash is persisted.

## Testing

Run all tests:

```bash
dotnet test
```

The intended test coverage includes password/token behaviour, pagination logic, authentication success/failure, authorization failures, account deactivation, refresh-token rotation, and validation behaviour. Integration tests use a temporary SQLite database rather than an in-memory provider so relational behaviour remains representative.

## SOLID notes

- **SRP:** controllers handle HTTP; application services orchestrate use cases; repositories persist; token/password components handle security primitives.
- **OCP:** new repository/token implementations or policies can be added behind interfaces without rewriting application use cases.
- **LSP:** application services consume abstractions and are not tied to a concrete persistence/security implementation.
- **ISP:** focused interfaces (`IUserRepository`, `ITokenService`, `IPasswordHasher`, etc.) avoid a single broad infrastructure contract.
- **DIP:** Domain/Application define the abstractions; Infrastructure implements them; API composes dependencies.

## Deliberate non-production simplifications

- Email delivery is simulated.
- External identity providers are not used.
- SQLite is selected to minimize evaluator setup for this demonstration.
- Access-token revocation lists are not required because protected authorization rechecks account state/current roles and access tokens are short lived. Refresh tokens are explicitly revocable/rotating.
- A production system would normally add distributed rate limiting, secret management such as a cloud vault, structured security monitoring, HTTPS termination configuration, key rotation, and a controlled database migration pipeline.
