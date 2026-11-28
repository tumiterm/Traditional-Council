# Traditional Council Management System (TMS)

Multi-tenant ASP.NET Core MVC application for traditional council administration —
community members, villages and plots, burials and cemeteries, initiation schools,
levies and payments, disputes and hearings, trading permits, cultural events, and
community projects and opportunities.

Several councils (tenants) share a single database; each tenant is licensed with a
product key.

## Solution layout

| Project | Role |
| --- | --- |
| `ForekBase.Domain` | Entities, enums, value objects |
| `ForekBase.Application` | Service layer, interfaces, cross-cutting utilities |
| `ForekBase.Infrastructure` | EF Core `ApplicationDbContext`, repositories, migrations, security services |
| `ForekBase.Web` | MVC controllers, Razor views, middleware, composition root |
| `ForekBase.Test` | Legacy MSTest project (.NET Framework) — being replaced |

Dependency direction is `Web → Infrastructure → Application → Domain`.

## Prerequisites

- .NET 8 SDK
- SQL Server (LocalDB is fine for development)

## Configuration

**No secrets are committed.** `ForekBase.Web/appsettings.json` is tracked and holds
only non-sensitive structure; every credential is supplied at runtime from outside
the repository.

### Local development — user secrets

The web project has a `UserSecretsId`, so values live in your user profile, not the
repo. Set them once:

```powershell
cd ForekBase.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your connection string>"
dotnet user-secrets set "EmailSettings:Password" "<smtp password>"
dotnet user-secrets set "SMSSettings:SmsApiKey" "<winsms api key>"
dotnet user-secrets set "AppSettings:JwtUsername" "<forek api user>"
dotnet user-secrets set "AppSettings:JwtPassword" "<forek api password>"
dotnet user-secrets set "PayFast:MerchantId" "<merchant id>"
dotnet user-secrets set "PayFast:MerchantKey" "<merchant key>"
dotnet user-secrets set "PayFast:Passphrase" "<passphrase>"
dotnet user-secrets set "IronPdf:LicenseKey" "<ironpdf licence key>"
```

Review what is currently set:

```powershell
dotnet user-secrets list --project ForekBase.Web
```

### Hosting — environment variables

Use the same configuration keys with `:` replaced by `__`:

```
ConnectionStrings__DefaultConnection
EmailSettings__Password
SMSSettings__SmsApiKey
AppSettings__JwtUsername
AppSettings__JwtPassword
PayFast__MerchantId
PayFast__MerchantKey
PayFast__Passphrase
IronPdf__LicenseKey
```

Also set `AllowedHosts` to the real hostname(s) rather than `*`, and
`ASPNETCORE_ENVIRONMENT=Production`.

## Running

```powershell
dotnet restore
```

```powershell
dotnet build BaseProject.sln
```

```powershell
dotnet run --project ForekBase.Web
```

On startup the application applies any pending EF Core migrations and runs an
idempotent seeder that creates the `SuperAdmin` role, the controller-action
permission rows, and a bootstrap administrator.

Sign in at `/Auth/SignIn` with the account named by `Seed:AdminUsername`. If
`Seed:AdminPassword` is empty, a strong password is generated and written to the
application log **on first run only** — capture it from the console and change it
immediately. Set `Seed:Enabled` to `false` once the system is established.

## Database

Migrations live in `ForekBase.Infrastructure/Migrations`.

```powershell
dotnet ef migrations add <Name> --project ForekBase.Infrastructure --startup-project ForekBase.Web
```

```powershell
dotnet ef database update --project ForekBase.Infrastructure --startup-project ForekBase.Web
```

## Authorization model

Authorization runs in two layers:

1. **Framework layer** — a global fallback policy requires an authenticated user.
   Public endpoints opt out with `[AllowAnonymous]`.
2. **Permission layer** — `DbAuthorizationMiddleware` checks the requested
   controller/action/verb against role grants held in the
   `Authentication.ControllerAction`, `Authentication.Role`,
   `Authentication.RolePermission` and `Authentication.UserRole` tables, cached in
   memory by `PermissionCache`. Endpoints opt out with `[AllowAnonymousDb]`.

Controller actions are discovered into the database at startup by
`ControllerActionDiscoveryHostedService`. Newly discovered actions default to
**secured with no grants**, so a new endpoint is denied until a role is granted it —
the deliberate fail-closed default.

## Known work in progress

See [PROJECT-AUDIT.md](PROJECT-AUDIT.md) for the current issue list and the phased
remediation plan. Items still outstanding include tenant isolation (query filters),
the PayFast ITN handler, file-upload hardening, and replacing the legacy test
project.
