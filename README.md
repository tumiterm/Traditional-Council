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
repo — under `%APPDATA%\Microsoft\UserSecrets\forekbase-tms-dev-secrets\secrets.json`.

> **Set these in your own terminal, on the machine that will run the application.**
> They live in your user profile, outside the repository, so they do not travel with a
> clone, a container, a remote session or an agent's shell. A tool that writes them
> somewhere else can read them back quite happily and Visual Studio will still start
> with none — the symptom is a startup failure whose verdict line reads
> `no secrets file at ...` while the path looks correct. Confirm with
> `dotnet user-secrets list --project ForekBase.Web` **in the same terminal you will
> build from**, not anywhere else.

Set them once:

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


### Running against a local database

**Do not point `ConnectionStrings:DefaultConnection` at the hosted database.**
`Database:MigrateOnStartup` is `true`, so the first local run applies every pending
migration to whatever that connection string names — and some of those migrations
rewrite or delete rows. If you need the hosted string on your machine, keep it under a
different key and switch deliberately.

Local development uses SQL Server LocalDB, which ships with Visual Studio:

```powershell
cd ForekBase.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\MSSQLLocalDB;Database=tms_local;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```

The database is created and migrated on first run, and **persists between runs** — it is
development data, not a throwaway.

Two more settings make a local run usable:

```powershell
dotnet user-secrets set "Seed:AdminPassword" "<a password you choose>"
dotnet user-secrets set "License:SkipValidation" "true"
```

`Seed:AdminPassword` fixes the bootstrap administrator's password. Left empty, the seeder
generates one and writes it to the log on first run only — fine for a server, awkward
locally.

`License:SkipValidation` turns off the product-key gate. Without it every page redirects
to `/License/Activate`, because a freshly seeded tenant is unlicensed. **This is a
development convenience and belongs only in user secrets** — never in `appsettings.json`,
and never on a hosted environment. To exercise licensing properly instead, leave it unset
and use `/License/Generate` followed by `/License/Activate`.

Then run it:

```powershell
dotnet run --project ForekBase.Web
```

The launch profile serves `https://localhost:7006` and `http://localhost:5042`. Sign in at
`/Auth/SignIn` with `admin@forek.co.za` and the password you set above.

To start over, drop the database and run again:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "ALTER DATABASE tms_local SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE tms_local;"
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

**`dotnet ef` does not read user secrets.** It uses `ApplicationDbContextFactory`, which
deliberately ignores them so the tools can never reach production by accident. With no
`ConnectionStrings__DefaultConnection` set it falls back to a LocalDB database called
`TradCouncilDb` — *not* the one the application runs against. The factory prints which
database it is using on every invocation; read that line. To migrate the local database:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=(localdb)\MSSQLLocalDB;Database=tms_local;Trusted_Connection=True;TrustServerCertificate=True"
```

## Tests

```powershell
dotnet test ForekBase.Tests/ForekBase.Tests.csproj
```

The tests run against **SQL Server LocalDB**, not an in-memory provider. EF Core's InMemory
provider does not enforce unique indexes, and much of what is being tested is unique indexes,
so it would let every duplicate test pass while proving nothing. SQLite cannot be used either:
it has no schemas, so `MasterData.Contacts` and the other schema-qualified tables collide.

Each test creates its own throwaway database named `tms_test_<guid>` and drops it afterwards.
**The development database `tms_local` is never opened by the tests.** If a run is killed
part-way it may leave one behind; anything matching `tms_test_%` is safe to drop.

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
