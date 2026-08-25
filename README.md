# Regional Infrastructure Intelligence Demo API

This is a fictional ASP.NET Core 8 API built for a technical assessment. It manages demonstration user accounts, authentication, and role-based access.

The project is not intended for production use, but I have tried to make the security decisions realistic and keep the code easy to follow.

## What it includes

- Administrator-managed user registration
- Login, logout, and password-reset simulation
- JWT access tokens and rotating refresh tokens
- User profile viewing and editing
- Account activation and deactivation
- Role assignment and removal
- User search, filtering, and pagination
- Authentication event logging
- Swagger documentation
- Unit and integration tests
- Docker-based local setup

## Technology

- .NET 8 and ASP.NET Core Web API
- Entity Framework Core
- SQLite
- JWT bearer authentication
- xUnit
- Docker and Docker Compose

## Project structure

- `Domain` contains the entities, roles, and repository contracts.
- `Application` contains request models and the authentication/user services.
- `Infrastructure` contains EF Core, SQLite repositories, password hashing, and token generation.
- `Api` contains controllers, authorization handlers, middleware, Swagger, and startup configuration.
- `Tests` contains unit tests and API integration tests.

I used repository interfaces to keep the application services separate from EF Core. This is slightly more abstraction than a small API strictly needs, but it makes the responsibilities and dependencies clear for the assessment.

## Roles

The four demonstration roles are:

- `Administrator` - manages accounts and roles and can view authentication events.
- `Developer` - can use developer and read endpoints.
- `DataReviewer` - can search users and use review/read endpoints.
- `Viewer` - has read-only demonstration access.

Authorization checks the user's current account status and roles in the database. This means that deactivating an account or removing a role takes effect immediately, even if the user still has an unexpired access token.

## Running with Docker

1. Copy `.env.example` to `.env`.
2. Replace both placeholder values in `.env`.
3. Start the application:

```bash
docker compose up --build
```

Swagger will be available at `http://localhost:8080/swagger`.

The SQLite database is stored in a Docker volume, so it is retained when the container is restarted.

## Running with the .NET SDK

The .NET 8 SDK is required. Set a signing key of at least 32 characters and a password for the demonstration accounts.

PowerShell:

```powershell
New-Item -ItemType Directory -Path src/SecureUserManagement.Api/data -Force
$env:Jwt__SigningKey = "replace-with-a-random-string-of-at-least-32-characters"
$env:DEMO_ACCOUNT_PASSWORD = "replace-with-a-strong-demo-password"
dotnet run --project src/SecureUserManagement.Api
```

Bash:

```bash
mkdir -p src/SecureUserManagement.Api/data
export Jwt__SigningKey='replace-with-a-random-string-of-at-least-32-characters'
export DEMO_ACCOUNT_PASSWORD='replace-with-a-strong-demo-password'
dotnet run --project src/SecureUserManagement.Api
```

In Development, Swagger is available at the URL shown in the application output.

## Demo accounts

When `DemoAccounts:Enabled` is enabled, startup creates:

- `admin@example.test`
- `developer@example.test`
- `reviewer@example.test`
- `viewer@example.test`

They all use the value supplied through `DEMO_ACCOUNT_PASSWORD`. No working password or signing key is committed to the repository.

Example login request:

```json
{
  "email": "admin@example.test",
  "password": "<value of DEMO_ACCOUNT_PASSWORD>"
}
```

The response contains an access token and a refresh token. In Swagger, paste the access token into the **Authorize** dialog.

## Main endpoints

Authentication:

- `POST /api/auth/login`
- `POST /api/auth/refresh`
- `POST /api/auth/logout`
- `POST /api/auth/forgot-password`
- `POST /api/auth/reset-password`

Profile:

- `GET /api/profile`
- `PUT /api/profile`

User management:

- `POST /api/users`
- `GET /api/users`
- `GET /api/users/{id}`
- `PATCH /api/users/{id}/status`
- `POST /api/users/{id}/roles`
- `DELETE /api/users/{id}/roles/{role}`

The Swagger page shows the request models and the policy required by each endpoint.

## Tests

Run the complete test suite with:

```bash
dotnet test
```

The integration tests start the real API with a temporary SQLite database. They cover login, validation responses, permission failures, administrator user management, account deactivation, and refresh-token rotation.

## Security decisions

- Passwords are processed with ASP.NET Core's versioned password hasher and are never stored as plaintext.
- Access tokens expire after 15 minutes by default.
- Refresh and password-reset tokens are random values; only their SHA-256 hashes are stored.
- Refresh tokens are rotated and the previous token cannot be reused.
- Password resets revoke existing refresh tokens.
- Login and password-reset endpoints are rate limited.
- Login and forgot-password responses avoid revealing whether an account exists.
- Validation and application errors use `ProblemDetails` responses.
- Secrets are supplied through configuration or environment variables.

## Simplifications

I chose SQLite so the project can be reviewed without additional infrastructure. Database migrations run during startup, and email delivery is simulated by returning the reset token in Development.

For a production system, I would run migrations as a deployment step, use managed secret storage, add structured security monitoring and distributed rate limiting, and use a production relational database.
