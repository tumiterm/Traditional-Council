# Traditional Council Management System — Code Audit & Remediation Plan

Audit date: 2026-11-28 · Branch `master` @ `74fec91` · .NET 8 / ASP.NET Core MVC

**Status:** builds clean (0 errors, 232 warnings). The architecture is sound in outline
(Domain / Application / Infrastructure / Web, repository + unit-of-work, DB-driven RBAC,
per-tenant licensing). The domain coverage is genuinely broad — ~69 entities spanning
community members, villages, plots, burials, initiation schools, levies/payments,
disputes/hearings, trading permits, cultural events, projects and opportunities.

The gap is between that outline and the wiring. A fresh deployment cannot log in,
production credentials are in git history, and tenant isolation does not exist.
Details below, by severity.

---

## P0 — Secrets exposure (act first; code changes alone cannot fix this)

1. **Live credentials committed to git** in `ForekBase.Web/appsettings.json`, present in at
   least 8 commits of history (`3bd4d5d`, `07896c0`, `d15b5d2`, `8b0fcb5`, `e9648f5`,
   `54dc0f1`, `95b001b`, `1fe0651`). Exposed:
   - SQL Server login for the live hosted DB (`SQL8005.site4now.net`, `db_ac43c8_tribal`)
   - SMTP account password (`smtp.forek.co.za`)
   - WinSMS API key
   - Forek API JWT username + password
   - PayFast merchant key **and** passphrase

   Every one must be **rotated**, not merely deleted — they are in history and in any
   clone or fork. Removing the line protects nobody.

2. `.gitignore` has **no rule for `appsettings*.json`** and no secrets rules at all.

3. **IronPDF licence key hardcoded** at `ForekBase.Web/Program.cs:50` — and it is a
   *trial* key that **expired 26 Aug 2025**. PDF output is currently watermarked or
   failing. Decide: buy a licence, or migrate to QuestPDF (MIT).

4. `"AllowedHosts": "*"` — no host-header filtering.

---

## P0 — Functional blockers (not deployable as-is)

5. **A fresh deployment cannot log in — the app locks everyone out, including the login
   page.** Four faults combine:
   - `ControllerActionDiscoveryHostedService.cs:86` — `IsSecured = !allowAnon` is
     **commented out**, so discovery can never mark an endpoint anonymous.
   - `ControllerAction.IsSecured` defaults to `true` in the entity.
   - There is **no seed data** for `Role`, `UserRole`, `RolePermission` (no `HasData`, no
     seeder anywhere).
   - `/Auth/SignIn` is **not** marked `[AllowAnonymousDb]` (only `UnlicensedWelcome` and
     one `HomeController` action are).

   Result: `PermissionCache.AuthorizeAsync` finds no mapping for any key and returns
   `false` → `403 "Access denied"` on every request, login included. The system is usable
   only after undocumented manual SQL seeding.

6. **`PermissionCache` is not a cache.** Registered `AddScoped` (`Program.cs:120`) but it
   holds `_initialized` / `_actionRoles` / `_publicEndpoints` in *instance* fields. A new
   instance per request means `EnsureInitializedAsync()` re-reads **all** ControllerActions
   + **all** RolePermissions + **all** Roles from the database on **every single HTTP
   request**, plus a 4th query for user roles. Must be `AddSingleton`.

7. **Soft delete silently does nothing.** `Repository.DeleteEntityAsync` runs with
   `_useSoftDelete = true` by default, and in that branch `entity.IsActive = false` is
   **commented out** (`Repository.cs:183`) — it just calls `dbSet.Update(entity)`. Every
   delete action in the application is a no-op that reports success.

8. **PayFast integration is broken and unverifiable.**
   - `PayfastService.cs:56-58` — the signature is computed and then **thrown away**; it is
     never added to `orderedData`. The form posts unsigned.
   - `PayfastService.cs:117` — `Console.WriteLine` logs the signature string, which
     **includes the passphrase**.
   - `ReturnUrl` / `CancelUrl` / `NotifyUrl` are all hardcoded to `https://localhost:7006/...`.
   - `NotifyUrl` points at a *page* (`/Levy/AddCommunityMemberLevy`), not an ITN webhook
     handler. There is **no server-side verification** of payment outcome, so a user can
     return to the success URL and self-report a levy as paid.

9. **`ExceptionMiddleware` will throw inside its own catch block.** It sets
   `ViewName = context.Request.Path.Value.TrimStart('/')` (`:70-74`) — it looks for a Razor
   view named after the request URL, which almost never resolves. It is also registered in
   **both** the dev and prod branches (`Program.cs:144` and `:151`), so the developer
   exception page is never reachable.

10. **No `Database.Migrate()` and no seeding** anywhere. Deployment needs a manual
    `dotnet ef database update` plus manual permission seeding, none of it documented
    (there is no README).

11. Migration `20260130150743_First` is **empty** (no-op `Up`/`Down`) and future-dated.

---

## P0/P1 — Security design

12. **Zero `[Authorize]` attributes in the entire codebase.** `app.UseAuthorization()`
    therefore enforces nothing; all authorization rests on `DbAuthorizationMiddleware`.
    There is no defence in depth — reorder or bypass that one middleware and everything is
    open. Worse, `PermissionCache.AuthorizeAsync` **returns `true`** when a request has no
    `controller`/`action` route values (`PermissionCache.cs:64-69`), so any non-MVC
    endpoint is unprotected (the SignalR hub at `/hubs/userCount` included).
    Fix: add a global `AuthorizationPolicy` fallback (`RequireAuthenticatedUser`) with
    explicit `[AllowAnonymous]`, and keep DB permissions as the second layer.

13. **Multi-tenancy is not enforced at all.** Only `UserAccount` and `ProductKey` carry
    `TenantId`; **no** other entity does, and there are **zero** `HasQueryFilter` calls.
    Licensing is per-tenant, but any authenticated user can read and write every other
    council's community members, plots, levies, burial records and disputes. For a
    per-tenant licensed product this is the single biggest design gap.

14. **No brute-force protection on login** — no lockout, no failed-attempt counter, no rate
    limiting, no CAPTCHA. `UserAccount` has no `AccessFailedCount` / `LockoutEnd`.

15. **CSRF gaps.** `[AutoValidateAntiforgeryToken]` is commented out on `AuthController`
    (`:25`); the `SignIn` POST has no token. 41 `[ValidateAntiForgeryToken]` against 49
    `[HttpPost]` actions. Should be global via `AutoValidateAntiforgeryTokenAttribute`.

16. **Cookie / session not hardened.** No `SecurePolicy = Always`, no `SameSite`, no
    explicit `HttpOnly`, no session cookie config. Session idle timeout is **10 hours**;
    `SignInUserAsync` is always called with `rememberMe: true` (`AuthController.cs:179`),
    hardcoding persistent 8-hour cookies regardless of user choice.

17. **Unrestricted file upload** (`FileOperations.UploadFileAsync`):
    - no extension allowlist, no MIME/content-sniff check, no size limit
    - the extension is taken raw from `file.FileName` (only the *base name* is sanitized)
    - files are written **inside `wwwroot`**, which `UseStaticFiles()` serves directly
      → stored XSS via uploaded `.html`/`.svg`, plus arbitrary file hosting
    - the target directory is never created → `FileStream` throws if missing
    - `RemoveFileAsync` passes a stored filename straight into `Path.Combine` (`:115`)
      → **path-traversal delete** if that value is attacker-influenced.

18. **`EncryptionHelper` is cryptographically broken** — hardcoded AES key *and a hardcoded
    static IV* (`:22-23`), so identical plaintext always yields identical ciphertext, and
    there is no authentication tag. Use AES-GCM with a per-record nonce and a key from
    configuration / Key Vault.

19. **Middleware order.** `UseProductKeyValidation()` runs *before* `UseAuthentication()`
    (`Program.cs:158-160`), so licence decisions cannot see the current user or tenant.
    Its bypass list also includes `path.Contains(".")` — any dotted path skips licensing
    entirely.

20. **Two competing authorization sources of truth**: the `eRole` enum on `UserAccount`
    (drives sign-in redirect and the licence bypass for `SuperAdmin`) *and* the
    `Role`/`UserRole`/`RolePermission` tables (drive the middleware). They can disagree.

---

## P1 — Data model & performance

21. **The schema is almost entirely `nvarchar(max)`** — ~9,900 occurrences across
    migrations; only **9 of 69** entities declare any `MaxLength`/`StringLength`.
    `nvarchar(max)` cannot be indexed and bloats storage and memory.

22. **Almost no indexes.** Corrected on re-check: there are **four** unique indexes,
    declared with the EF Core `[Index]` data annotation rather than `HasIndex` —
    `BurialSite(CemeteryId, PlotNumber)`, `DeathReport(CommunityMemberId)`,
    `ProductKey(Key)` and `Tenant(Name)`. There are still **zero** `HasIndex` calls in
    `ApplicationDbContext`, and the hottest lookups in the app remain unindexed:
    `UserRole.UserId`, `ControllerAction(ControllerName, ActionName, HttpMethod)`,
    `UserAccount.Username`.

23. **No unique constraint on `UserAccount.Username`** — `RegisterAsync` does
    exists-check-then-insert, a classic race that will create duplicate accounts under
    concurrency.

24. **No pagination anywhere.** Services call `GetAllAsync` with eager `includes` (e.g.
    `CommunityMembersService.cs:212` pulls every member with 5 includes). This will not
    survive real data volumes.

25. **Duplicate user entities**: `Domain/Entities/User.cs` and
    `Domain/Entities/Authentication/UserAccount.cs`. `UserRole.User` navigates to `User`,
    while `PermissionCache` filters `UserRole.UserId` by a `UserAccount` id. Needs
    reconciling to one.

26. **Unit-of-work boundary is broken.** `CreateEntityAsync` does *not* save, but
    `UpdateEntityAsync` and `DeleteEntityAsync` call `_db.SaveChangesAsync()` themselves —
    so multi-step operations are not atomic and partial writes are possible.

27. **Repository generics give fake type safety.** `Repository<T>`'s methods declare their
    own `<TEntity>`, ignoring `T`, so `uow.UserAccount.GetAllAsync<Plot>()` compiles and
    runs. The repository type parameter is decorative.

28. **`isDirtyRead` is a lie.** It maps to `TagWith("WITH (NOLOCK)")`, which only emits a
    SQL *comment*. No NOLOCK hint is applied. Either implement it via an isolation level or
    remove the parameter.

29. **No audit interceptor** — `CreatedBy` / `ModifiedBy` / `ModifiedOn` exist on every
    entity but default to `"System"` and are set by hand, or not at all. One `SaveChanges`
    interceptor should stamp them, plus `TenantId`.

---

## P1 — Dependencies

30. **EF Core is on a prerelease: `8.0.0-rc.2.23480.1`** across Infrastructure and Web
    (also `Identity.EntityFrameworkCore 8.0.0-rc.2`). Ship-blocker — move to 8.0.x stable.
31. `System.Data.DataSetExtensions` — a **deprecated .NET Framework** package (and
    `4.6.0-preview3` in Infrastructure); should not be referenced on .NET Core at all.
32. `Microsoft.AspNetCore.Mvc.Core 2.3.0` (ASP.NET Core 2.x) referenced from a net8
    library; `Microsoft.AspNetCore.Http.Features 5.0.17` in **Domain**;
    `Microsoft.Extensions.Hosting.Abstractions 9.0.9` mixed into a net8 project.
33. No `Directory.Packages.props` / central package management — versions drift per project.
33b. **AutoMapper 14.0.0 has three known high-severity advisories** (surfaced by NuGet
     once restore was re-run): CVE-2026-128082 / GHSA-6vhm-j9h7-f9gh,
     CVE-2026-128081 / GHSA-gpwp-5797-mjff, CVE-2026-32933 / GHSA-rvv3-g6hj-g44x.
     All three are CWE-674 uncontrolled recursion — availability-only DoS: a
     sufficiently deep object graph overflows the stack and takes down the whole
     worker process (not just the request). No data disclosure, no code execution.
     Fixed in **15.1.4** / **16.3.0**; there is no 14.x patch.
     **Deliberately not upgraded** — AutoMapper 15+ is both a breaking major version
     and a licensing change (commercial above a revenue threshold), so it is a
     business decision. Realistic exposure here looks low: mapping is EF entity ->
     view model, with no dictionary/ExpandoObject/object-typed mapping of request
     input, which is where the advisories concentrate. Worth confirming before
     accepting the risk.

## P1 — Layering (Clean Architecture violations)

34. **All 77 ViewModels live in `ForekBase.Domain`** (`Domain/Entities/ViewModels/`) —
    presentation concerns inside the domain layer.
35. **Domain references ASP.NET Core packages** (Identity.EFCore, Http.Features) and
    Application references `Microsoft.AspNetCore.Http.Abstractions`. The inner layers
    should be framework-free.
36. `Domain/Entities/ErrorViewModel.cs` and `Domain/InitiationSchool.cs` (stray, outside
    `Entities/`) are misplaced.

## P2 — Dead code & housekeeping

37. Orphan **`ForekBase/`** project — the default MVC template, **not in the solution** but
    tracked in git, carrying its own `appsettings.json`, `Program.cs`, controllers and a
    full bootstrap/jquery `wwwroot`.
38. Orphan **`ForekBase.Application.Common.Interfaces.Licensing/`** folder — one file, not
    in the solution, duplicating
    `ForekBase.Application/Common/Interfaces/Licensing/IProductKeyService.cs`.
39. `Program.cs:129-139` — a controller-action scan whose result is computed and never used
    (dead; duplicates the hosted service).
40. `packages/` + `packages.config` remnants from the old-style test project.
41. ~~`.vs/` tracked in git~~ — corrected on re-check: it is untracked. Now also gitignored.

## P2 — Testing, CI, operability

42. **Effectively no tests.** `ForekBase.Test` is a **.NET Framework 4.7.2** MSTest project
    using `packages.config`, containing one empty `TestMethod1()`. It cannot even reference
    the net8 projects. Needs replacing with a net8 xUnit project.
43. **No CI, no README, no `.editorconfig`, no `Directory.Build.props`, no Dockerfile.**
44. **No health check** — `DbAuthorizationMiddleware` and the licence middleware both
    exempt `/health`, but nothing maps it.
45. **No structured logging.** `wwwroot/logs/` exists but nothing writes to it; no Serilog,
    no provider config. Default console logging only.
46. **232 build warnings**, mostly CS8600/8602/8618 nullability — `Nullable` is enabled in
    Web only, and the warnings are being ignored rather than fixed.
47. `AspNetCoreHostingModel = OutOfProcess` combined with `UseHttpsRedirection()` is a
    common source of redirect loops behind IIS / reverse proxies.
48. Fat controllers — `CommunityMemberController` injects **13** services; several
    `catch (Exception) { throw; }` blocks add nothing; dropdowns are wired through `ViewBag`.

---

# Remediation plan

Ordered so each phase leaves the system more deployable than the last. Phases 0 and 1 are
prerequisites for anything else being meaningful.

### Phase 0 — Contain the secrets exposure
- Rotate **all six** credential sets (SQL login, SMTP, WinSMS, Forek JWT, PayFast key +
  passphrase). Treat them as public.
- Move configuration to user-secrets locally and environment variables / Key Vault in
  hosting. Commit a sanitized `appsettings.template.json`.
- Add `appsettings*.json` (except the template), `.vs/`, `packages/` to `.gitignore`.
- Decide on history: BFG / `git-filter-repo` purge + force-push, or accept history and rely
  on rotation. Rotation is mandatory either way.
- Resolve the IronPDF licence (purchase, or swap to QuestPDF).

### Phase 1 — Make it start, log in, and fail closed
- Fix the lockout: restore `IsSecured = !allowAnon`, mark `SignIn` / `Register` / error /
  licence endpoints `[AllowAnonymousDb]`, and add an idempotent **seeder** (SuperAdmin role,
  an initial admin user, ControllerAction rows, RolePermission grants).
- `PermissionCache` → `AddSingleton`; make reload explicit and thread-safe; stop querying
  user roles on every request (cache with a short TTL or memoize per request).
- Add a **global authorization fallback policy** plus explicit `[AllowAnonymous]`; deny
  non-MVC endpoints by default rather than allowing them.
- Add global antiforgery; restore it on `AuthController`.
- Harden cookies and session (`SecurePolicy.Always`, `SameSite.Lax`, `HttpOnly`, sane
  timeouts, honour a real "remember me" checkbox).
- Add login lockout + rate limiting (`AddRateLimiter`, `AccessFailedCount` / `LockoutEnd`).
- EF Core and Identity → **8.0.x stable**; drop `DataSetExtensions` and the ASP.NET Core
  2.x / 5.x stragglers; add `Directory.Packages.props`.
- Move `UseProductKeyValidation()` after `UseAuthentication()`; replace the
  `Contains(".")` bypass with a real static-file check.

### Phase 2 — Fix the broken behaviour
- Implement soft delete properly (constrain `IRepository` to an `IEntity` with `IsActive`,
  set the flag, add a global `IsActive` query filter).
- Rewrite `ExceptionMiddleware`: a single fixed error view, proper ProblemDetails for API
  paths, registered **once**, with `UseDeveloperExceptionPage` in Development.
- PayFast: attach the signature to the payload, remove the `Console.WriteLine`, move URLs to
  configuration, and add a real **ITN handler** that verifies the signature, the source IP
  and the amount server-side before marking a levy paid.
- Repository/UoW: make writes non-saving and commit only through
  `IUnitOfWork.SaveChangesAsync`.
- Remove or correctly implement `isDirtyRead`.
- Lock down uploads: extension + MIME allowlist, size cap, GUID-only filenames, store
  **outside** `wwwroot` and serve through a controller; validate paths on delete.
- Replace `EncryptionHelper` with AES-GCM, per-record nonce, key from configuration.

### Phase 3 — Tenant isolation *(needs a product decision first)*
- Introduce an `ITenantScoped` interface (`TenantId`) across tenant-owned entities.
- Global query filters on every such entity, driven by `ICurrentUserContext`.
- A `SaveChanges` interceptor stamping `TenantId` + audit fields.
- A backfill migration assigning existing rows to a tenant.
- Reconcile `User` vs `UserAccount` into one entity, and collapse `eRole` and the DB role
  tables into a single source of truth.

### Phase 4 — Data model & performance
- Add `MaxLength` across entities (or a convention that eliminates `nvarchar(max)`) plus a
  migration.
- Indexes: `UserAccount.Username` (unique), `UserRole.UserId`,
  `ControllerAction(ControllerName, ActionName, HttpMethod)` (unique), plus FK indexes.
- Pagination on every list endpoint and `GetAll*` service method.
- Replace magic-string `includes` with typed include expressions.

### Phase 5 — Structure, tests, CI
- Move ViewModels from Domain into Web; strip ASP.NET Core packages from Domain and
  Application.
- Delete the orphan `ForekBase/` and `...Interfaces.Licensing/` folders, the dead scan in
  `Program.cs`, and `packages/`.
- Replace `ForekBase.Test` with a net8 xUnit project; start with the security-critical paths
  (PermissionCache, UserAccountService, PayFast signature, upload validation).
- Add CI (build + test + `dotnet format`), a README with real setup/deploy steps,
  `.editorconfig`, `Directory.Build.props`, a `/health` endpoint, Serilog, and begin burning
  down the 232 warnings (`TreatWarningsAsErrors` once near zero).

---

# Progress log

## 2026-11-28 — Phase 0 (secrets) and Phase 1 (make it start, log in, fail closed)

Verified by running the application against a throwaway LocalDB database, first against an
empty schema and then repeatedly against the seeded one. Both throwaway databases were
dropped afterwards. **Nothing was run against the hosted production database.**

### Fixed

| # | Issue | What changed |
| --- | --- | --- |
| 1, 2 | Live credentials committed | All 8 values moved into the `dotnet user-secrets` store (`UserSecretsId` added to `ForekBase.Web`). `appsettings.json` keeps only non-secret structure. `.gitignore` gained secrets rules. **Rotation is still outstanding and is the user's to do.** |
| 3 | IronPDF trial key hardcoded, expired | Reads `IronPdf:LicenseKey` from configuration; unset means unlicensed rather than a crash. |
| 5 | Fresh deploy could not log in | `IsSecured = !allowAnon` restored; discovery rewritten onto `IActionDescriptorCollectionProvider`; `[AllowAnonymousDb]` applied to sign-in, register, sign-out and the error pages; idempotent seeder added. |
| 5b | **New:** `SignInAsync` blocked *every* user, SuperAdmin included, when the tenant licence was invalid — so the AuthController SuperAdmin bypass was unreachable and nobody could sign in to activate a licence | Licence policy removed from the service; AuthController remains the single place that decides, and still exempts SuperAdmin. |
| 5c | **New:** successful SuperAdmin sign-in redirected to `Employee/EmployeeInfo`, and an unassigned role to `Global/AccessDenied` — neither controller exists, so login ended on a 404 | Redirect map rewritten over real targets; `returnUrl` now honoured for every role instead of only non-Admin/Basic. |
| 6 | `PermissionCache` reloaded the whole graph per request | Registered singleton; immutable snapshot swapped atomically; captive `ICurrentUserContext` dependency removed (principal now read from the passed `HttpContext`); user-role lookup cached 60s. Measured: **1 load per process across many requests**, previously 1 per request. |
| 12 | No `[Authorize]` anywhere; non-MVC endpoints allowed unconditionally | Global `FallbackPolicy` requires an authenticated user; `AllowAnonymousDbAttribute` now implements `IAllowAnonymous` so one attribute covers both layers; matched non-MVC endpoints now require authentication instead of being allowed. |
| 14 | No brute-force protection | Fixed-window rate limit (10 attempts / 5 min / IP) on sign-in and register. Verified: 429 after the 10th attempt. |
| 15 | CSRF gaps | `AutoValidateAntiforgeryTokenAttribute` applied globally; `_Layout` attaches the token to jQuery `$.ajax` and `window.fetch` so AJAX callers are covered. Verified: tokenless POST → 400. |
| 16 | Cookies and session not hardened | `HttpOnly`, `SameSite=Lax`, `SecurePolicy` (environment-aware), session idle 10h → 60min, real remember-me checkbox instead of a hardcoded `true`. |
| 19 | Licence middleware ran before authentication; `Contains(".")` bypass | Moved after `UseAuthentication`/`UseAuthorization`; bypass replaced with a routing-aware static-asset check. |
| 9 | `ExceptionMiddleware` registered in both branches | Development now uses `UseDeveloperExceptionPage`. (The middleware's own `ViewName`-from-path defect is still open — Phase 2.) |
| 10 | No migrate, no seed | `MigrateAsync` on startup behind `Database:MigrateOnStartup`; seeder behind `Seed:Enabled`. |
| 30–32 | Prerelease / wrong packages | EF Core and Identity `8.0.0-rc.2` → **8.0.34 stable**. Dropped `System.Data.DataSetExtensions`, `Microsoft.CSharp`, `Microsoft.AspNetCore.Mvc.Core 2.3.0`, `Http.Features 5.0.17`, `Http.Abstractions 2.3.0`, `Hosting.Abstractions 9.0.9`; replaced with `FrameworkReference Microsoft.AspNetCore.App`. |
| 44 | `/health` exempted but never mapped | Mapped (liveness only). |
| — | **New:** `UnitOfWork.SaveChangesAsync` reported "Save failed" whenever `SaveChanges` returned 0 | 0 is the normal result when nothing is pending; it is no longer treated as an error. Found by running the seeder twice. |
| — | **New:** no validation summary on the sign-in or register views, so every `ModelState` error was silently discarded and the form just reloaded blank | `asp-validation-summary` added to both; `returnUrl` now round-trips through a hidden field. |
| — | **New:** `dotnet ef` executed `Program.cs`, so tooling would have applied the startup migration to whatever connection resolved — i.e. `migrations add` could migrate production | `ApplicationDbContextFactory` (`IDesignTimeDbContextFactory`) added; the tools no longer execute `Program.cs`. |
| 39 | Dead controller-action scan in `Program.cs` | Removed. |

### Corrected in this audit

- **#22** — there *are* four unique indexes, via the `[Index]` attribute rather than `HasIndex`.
- **#41** — `.vs/` was never tracked.

### Newly found, still open

- **#33b** — AutoMapper 14.0.0 carries three high-severity DoS advisories. Not upgraded: 15+ is a breaking major version *and* a licensing change. Needs a decision.
- **Shadow-state foreign keys.** EF warns at startup that `UserRole.UserId1` and
  `Opportunity.ProjectId1` were created in shadow state because of conflicting property
  names. For `UserRole` this is the `User` vs `UserAccount` duplication (#25) showing up at
  runtime: the `UserRole.User` navigation points at `User` while `PermissionCache` filters
  on the unmapped `UserId` scalar. Two columns, one concept — must be resolved with #25.
- **`HomeController.Index()` throws `NotImplementedException`.**
- **`ErrorController.Error()`** dereferences `IExceptionHandlerPathFeature` without a null
  check, and nothing calls `UseExceptionHandler`, so that feature is never populated.
- **Auth views reference actions that do not exist** on `AuthController`:
  `ToggleActive`, `ResetPassword`, `ForcePasswordExpiry`, `ResendVerification`,
  `DeleteUser`. The views are ahead of the controller.
- **Decimal precision** not configured on `Beneficiary.PercentageShare` and other decimal
  properties; EF warns values will be silently truncated.

### Deliberately deferred

- **Account-level lockout** (`AccessFailedCount` / `LockoutEnd`). IP rate limiting ships
  now; per-account lockout needs `SignInAsync` to return a richer result than
  "view model or null" so the caller can tell "wrong password" from "locked out". That is
  a change to the auth contract and belongs with the Auth/UserAccount feature slice.
- `AspNetCoreHostingModel = OutOfProcess` left as-is; it is a deployment choice.
  `UseForwardedHeaders` was added so the forwarded scheme survives IIS TLS termination.

---

## 2026-11-28 — Feature slice 1: CommunityMember

Full vertical pass: entity → repository → service → controller → views, plus one migration.
Verified by running the application against a throwaway LocalDB database seeded with
reference data and members, exercising every path over HTTP, then dropping the database.
**Nothing was run against the hosted production database.**

### Broken behaviour fixed

| Issue | Detail |
| --- | --- |
| **Members could not be opened from the list at all** | `GetCommunityMember` was `[HttpPost]` only, but `GetCommunityMembers.cshtml` links to it with `<a asp-route-id="...">` — a GET. Every "Open" button could only ever return 405. Now accepts GET and POST. *Verified: GET details → 200.* |
| **Details page showed a blank email and blank address** | `GetCommunityMemberByIdAsync` hand-projected the view model and filled the flat fields but left `Address` and `ContactDetails` null — and the view reads `member.Address?.StreetLine` / `member.ContactDetails?.Email`. Meanwhile `GetCommunityMemberByIdNumberAsync` used AutoMapper and did the opposite: navigations filled, flat fields empty, so the residence and employment letters printed blank addresses. One `CommunityMemberProfile` now fills both halves. *Verified: email, street and city render on both the GET and the search path.* |
| **Registration accepted anything** | The controller's `ModelState.IsValid` check was commented out and the service validated nothing. Restored, plus server-side validation using the already-present but unused `ValidationHelper.IsValidRsaIdentityNumber` / `IsValidEmailAddress`. *Verified: Luhn-invalid ID rejected with a message; valid ID → 302 to the list; duplicate rejected.* |
| **Unknown id or ID number returned a 500** | `GetCommunityMemberByIdAsync` never null-checked the query result before reading `member.Address.city`; `GetCommunityMemberByIdNumberAsync` tripped a guard clause. A search that finds nothing is an ordinary outcome — both now return null and the controller redirects with a message. *Verified: 302, not 500.* |
| **Exceptions were destroyed** | `GetCommunityMemberByIdNumberAsync` did `catch (ex) { _logger.LogError(ex.Message, ex); throw new Exception(ex.StackTrace); }` — wrong logger overload (message as template, exception as argument) and a rethrow whose *message was the stack trace*, discarding the original type, message and stack. |
| **Employment letter crashed for members with no opportunities** | `assignedOpps.OrderByDescending(...)` ran *before* the null/empty check, so the friendly `BadRequest` was unreachable. Reordered, and the no-opportunity case now redirects with a message. |
| **Residence letter printed the municipal logo as the mayor name** | `Mayor = ward.Municipality.Logo`. `Municipality.Mayor` exists and is now used. `ward` and `ward.Municipality` were also dereferenced unguarded. |
| **`DeleteCommunityMemberAsync` threw `NotImplementedException`** | Implemented as a soft delete (`IsActive = false`); members are referenced by burials, levies, plots and opportunities, so a hard delete would fail on the foreign keys or orphan history. |
| **Registration created junk data** | Every new member got a fabricated `Beneficiary` naming the member as their own beneficiary, and `QualificationFile` was set to the literal string `"File"`. Both removed. The same phone number was also written to both the primary and secondary cellphone fields. *Verified: no placeholder rows.* |
| **Dropdowns showed a number instead of a title** | `GetCommunityMembersForSelectAsync` interpolated `cm.Title` inside the projection, so the enum went into SQL as its underlying integer — "3 John Doe" rather than "Mr John Doe". Display text is now composed in memory. |
| **Edits to address, contact details and qualification were silently discarded** | `UpdateCommunityMemberAsync` loaded the entity with no includes and used `_mapper.Map(vm, entity)`. The flat view model fields have no counterpart on `CommunityMember`, so they went nowhere; the view model's `Ward`, `Village` and `Qualification` *entities* were mapped onto the tracked member, putting those unrelated rows into Modified state; and it saved twice. Rewritten as an explicit field-by-field update over the loaded aggregate, touching only foreign keys for related aggregates. |
| **Registration form broke on incomplete reference data** | A ward with no municipality or a village with no headsman threw a `NullReferenceException`. Also, a rejected submission redisplayed the form with empty dropdowns — only the GET populated them. Extracted `PopulateRegistrationDropdownsAsync` and made it null-tolerant. |
| **Village dropdown showed the surname twice** | `$"... Headsmen: {v.Headsmen.LastName} {v.Headsmen.LastName}"`. *Verified: now "Headsmen: Tumelo Dlamini".* |
| **`EmploymentConfirmation()` served fabricated personal data** | Hardcoded name, a plausible South African ID number and an invented chief. It is the Razor template for the PDF action, so it is now served empty. |
| **Audit fields were always "System"** | Every write hardcoded `CreatedBy`/`ModifiedBy`, so records never showed who captured them. Now taken from `ICurrentUserContext`. *Verified: member, address and qualification all stamped with the signed-in user.* |

### Performance and data

- **The members list loaded every living member on every request**, with five eager includes,
  then paginated in the browser. Added `ICommunityMembersRepository.GetPagedAsync` (the
  generic repository offers no `Skip`/`Take`), a `PagedResult<T>`, and server-side search
  over name, surname and ID number. The view occupation/gender/nationality selects now
  refine the current page; the search box and page size go to the server. The "All" page
  size option — which was what loaded the whole table — was removed.
  *Verified: `pageSize=2` returns 2 then 1 of 3 with distinct content; `search=Ndlovu` returns 1 of 1.*
- `GetAllContactInfoAsync` did not exclude deceased or deactivated members, so bulk email
  and SMS would have been addressed to deceased members. Now filtered.
- Migration `CommunityMemberFieldLengthsAndIdIndex`: `FullName`, `LastName`, `IDNumber`,
  `Occupation` and `Name` move off `nvarchar(max)`, and `IDNumber` gets an index — it is the
  natural key `GetCommunityMemberByIdNumberAsync` searches on and was a full table scan.
  The index is deliberately **non-unique**: an ID number is unique per tenant, not globally.
  The migration carries a pre-flight query in its remarks, because `ALTER COLUMN` fails
  rather than truncating if existing values are too long.
- Removed `ICommunityMembersRepository.Update`, which duplicated the generic
  `UpdateEntityAsync` and committed outside the unit of work. Nothing referenced it.

### Newly found, still open

- **`Spouse` and `Children` are two ends of one relationship.** The model maps
  `HasOne(Spouse).WithMany(Children).HasForeignKey(SpouseId)`, so `member.Children` contains
  every member who names that member as their *spouse*. There is no parent/child foreign key
  on `Members`. `NumberOfChildren` is therefore deliberately left unmapped rather than
  reporting a spouse count as a child count. Family structure belongs on the existing
  `Family` entity, which already has a `CommunityMembers` collection and a `FamilyId` column
  on `Members` — this needs a modelling decision.
- **Existing ID numbers may fail the Luhn check.** Validation now applies to records created
  or updated through the service, but says nothing about rows already in the database. Worth
  a one-off report over `MasterData.Members`.
- **Decimal properties have no configured precision** on `Beneficiary.PercentageShare`,
  `Cemetery.BurialFee`, `Cemetery.SizeSqMeters`, `Levy.Amount`, `Payment.Amount`,
  `PlotTransaction.Amount`, `Project.Budget` and `InitiationSchool.RegistrationFee`. EF warns
  on every startup that values will be silently truncated. Cross-slice; belongs with #21.
- **Two `IEntity` interfaces** exist — `ForekBase.Application.Common.Interfaces.IEntity` and
  `ForekBase.Domain.Entities.Common.IEntity` — which forced an explicit qualification here.
- **`CommunityMember` has no `TenantId`**, so every council still sees every other council
  members. Phase 3.
- **`ValidationResponse` never sets `IsSuccess`**, so that property is always false. Callers
  use `IsError`, so nothing is broken today, but the property is a trap.
- There is still **no edit or delete UI** for community members, although the service now
  supports both.

### Not changed, deliberately

- `GetAllCommunityMembersAsync` keeps its signature and remains unpaged: eight other
  controllers call it to populate dropdowns. Its null-dereference bugs are fixed and it is
  now documented as the wrong choice for list screens. Moving those callers to
  `GetCommunityMembersForSelectAsync` belongs with their own slices.
- `GetBeneficiaries` (a navigation property named like a method) left alone; renaming it
  touches the model snapshot and several migrations for no functional gain.

---

## 2026-11-28 — Feature slice 2: Levy / Payment

Full vertical pass: entities → repositories → services → PayFast → controller → views, plus
one migration with data repair. Verified by running against a throwaway LocalDB seeded with
a R500 levy and three members, exercising each path over HTTP, then dropping the database.
**Nothing was run against the hosted production database.**

### Money-integrity defects fixed

| Issue | Detail |
| --- | --- |
| **Levies were marked paid before any money arrived** | For EFT, card and mobile, `ActionPayment` recorded the payment and set `IsPaid = true` *before* redirecting the payer to PayFast. Abandoning checkout left a levy recorded as settled with nothing received. Gateway payments are now recorded `Pending` and settle only on a verified notification. *Verified: EFT payment → status Pending, levy still unpaid.* |
| **Nothing verified that money arrived** | There was no ITN endpoint at all — the configured notify URL pointed at the *AddCommunityMemberLevy page*. Added `PaymentNotify`, which checks the signature, posts the notification back to PayFast for confirmation, and requires the amount to match before settling. *Verified: forged signature discarded; correctly-signed-but-not-genuine notification also discarded because PayFast answered `INVALID` — it fails closed.* |
| **Every PayFast request was unsigned** | `GeneratePaymentData` computed a signature and then discarded it; the returned dictionary never held it, and the checkout view read a `ViewBag.Signature` nothing ever set. The view also collected the buyer's name and email *after* signing, which alone would break any signature. Buyer details now come from the member record and are signed with the payload. *Verified: the posted signature matches an independent MD5 recomputation over all 11 fields.* |
| **Any partial payment settled the whole levy** | `AddPaymentAsync` set `IsPaid = true` unconditionally, so R1 against a R500 levy marked it fully paid. Completed payments are now summed and the levy settles only when covered. *Verified: R100 of R500 → unpaid; a further R400 → paid; a further R50 → refused.* |
| **Transaction numbers were a random integer from 1 to 98** | `new Random().NextInt64(0001, 00099).ToString()` — 98 possible receipt references, so collisions were near-certain. Replaced with `PAY-{yyyyMMdd}-{10 hex}`, checked for uniqueness and backed by a unique index. |
| **Updating a payment overwrote an arbitrary row** | `GetEntityAsync<Payment>(p => p.Id == p.Id)` is always true, so it loaded whichever payment the database returned first and mapped the posted view model over it. The same bug existed in `LevyService`, `CommunityMemberLevyService`, `BeneficiaryService`, `PlotService`, `PlotOccupantService` and `PlotTransactionService` — **all seven fixed**. In `CommunityMemberLevyService` it was reachable from the payment flow, so settling a levy could settle the wrong member's. |
| **Cash payments were saved then reported as failed** | The success branch tested `response.IsSuccess`, which `ValidationResponse` never sets, so it was always false: the payment was written, the user was told it failed, redirected home, and got no receipt. |
| **Deleting a payment silently did nothing** | `DeletePaymentAsync` used the repository soft delete whose only mutation is commented out, so it reported success and changed nothing. Replaced with `VoidPaymentAsync`, which records the reversal, keeps the record for audit, and re-opens the levy if it is no longer covered. |
| **The payments list counted money never received** | `totalAmount` summed every row. With statuses now present, a cancelled payment would have been reported as income. Totals are split into Received and Not received, server and client side, and a status badge was added. *Verified: a cancelled R500 shows Received R0.00 / Not received R500.00.* |
| **Payment amounts had no configured precision** | `Levy.Amount` and `Payment.Amount` were unconfigured decimals; EF warned on every startup that values could be silently truncated. Both are now `decimal(18,2)`. |
| **A member could be assigned the same levy repeatedly** | The duplicate check was on `Id`, which for a new assignment is empty or freshly generated, so it never matched. Now keyed on (member, levy, unpaid). *Verified: duplicate assignment refused.* |
| **Nullable levy link dereferenced** | `CommunityMemberLevyId` is nullable by design, yet `.Value` was read unguarded in `AddPaymentAsync`, `ValidatePaymentAmountAsync` and `DownloadProofOfPayment`. |
| **Receipts carried placeholder contact details** | `"info@admin.co.za"` and `"013 790 0000"` were hardcoded onto every proof of payment; now read from the council record. The filename came from `DateTime.Now.ToShortTimeString()` — culture-dependent, contains a colon, and collided within the same minute; it now uses the transaction number. |
| **A hardcoded R250 payment page** | `HomeController.Pay` built a PayFast request for "Circumcision Registration" with no member, levy or payment record, so money taken through it was untraceable. Removed, along with its orphaned view. |
| **Hardcoded callback URLs** | Return, cancel and notify URLs were pinned to `https://localhost:7006` in configuration. They are now built from the live request, so they are correct in every environment. |
| **The passphrase was written to stdout** | `Console.WriteLine` logged the signature string, which includes the merchant passphrase. Removed. |
| **Amount formatting was culture-dependent** | `amount.ToString()` would emit `500,00` under an af-ZA locale and PayFast would reject it. Now invariant `F2`. |
| **Signature encoding upper-cased the data** | `Uri.EscapeDataString(...).ToUpper()` upper-cased the whole encoded value, not just the percent-escapes, so any field containing letters produced a signature PayFast could never reproduce. |

### Performance and other fixes

- `GetUnpaidLeviesByMemberId` read every levy assignment in the system and filtered in
  memory on each lookup; it now filters in SQL via a new service method.
- Added `IPaymentRepository.GetPagedAsync` and a paged payments query; the previous
  `GetAllPaymentsAsync` read the entire ledger with no includes.
- Indexed `Payment.CommunityMemberId`, `Payment.CommunityMemberLevyId`,
  `CommunityMemberLevy.CommunityMemberId` and `(CommunityMemberId, LevyId)`; sized the
  `Payment` text columns off `nvarchar(max)`.
- Audit fields now come from the signed-in user rather than a hardcoded `"System"`.
- Removed `IPaymentRepository.Update`, which committed outside the unit of work — which
  matters here because a payment and the levy it settles must commit together.

### Migration: `FinancePaymentStatusAndIndexes`

Hand-edited after scaffolding, because the generated version would have broken existing data:

- `Status` defaults to `0` (Pending), which would have made every historic payment stop
  counting towards its levy. Existing payments are backfilled to `Completed` with
  `ConfirmedOn = PaymentDate`.
- The unique index on `TransactionNumber` would have **failed to create**, since the old
  random 1–98 values collide. Duplicates, blanks and nulls are reassigned unique
  `PAY-LEGACY-*` values, with the original appended to `Notes` for audit.
- The migration's remarks carry a query for reviewing duplicates before applying it.

### Newly found, still open

- **`ValidationResponse.IsSuccess` is never set**, so it is always false. One live bug from
  this was fixed here, but any other caller testing `IsSuccess` is also silently wrong — it
  should either be computed from `IsError` or removed.
- **`CommunityMemberLevy.IsPaid`/`PaidDate` duplicate what the payment ledger already
  implies.** They are now kept consistent by the service, but nothing prevents drift if a
  payment is changed another way. A computed view or a check would be sturdier.
- **No concurrency token on `Payment` or `CommunityMemberLevy`**, so two simultaneous
  payments against the same levy can both pass the outstanding-balance check.
- **Existing production transaction numbers are meaningless** (values 1–98). The migration
  makes them unique but cannot recover what they were meant to identify.
- **No tenant scoping** on any finance entity. Phase 3.
- `Levy.Name` is an enum, so levy types are fixed in code; adding one needs a deployment.

### Not changed, deliberately

- `AddLevy`, `ActionPayment` and `SearchPayments` still load all members/levies for their
  dropdowns. They are bounded by the number of levies and members rather than payments, and
  moving them to `GetCommunityMembersForSelectAsync` belongs with those slices.
- Proof-of-payment and EFT PDF rendering still depends on IronPDF, whose licence is expired.

---

## 2026-11-28 — Phase 3: tenant isolation

Closes audit item #13, the cross-tenant data leak. Before this, only `UserAccount` and
`ProductKey` carried a tenant and there were no query filters, so any authenticated user
could read and write every other council's community members, plots, levies, payments,
burials and disputes.

Verified against a throwaway LocalDB holding two tenants, then dropped. **Nothing was run
against the hosted production database.**

### How it works

| Piece | Role |
| --- | --- |
| `ITenantContext` / `TenantContext` | Resolves the tenant from the signed-in user's `tenantId` claim, and provides `SuppressFilter()` for work that legitimately spans tenants. |
| `TenantModelConfiguration` | Adds a shadow `TenantId` column, an index on it, and a global query filter to every entity that is not explicitly exempt. |
| `ApplicationDbContext` | Implements `ITenantFilterSource` and stamps the tenant onto new rows in `SaveChanges`. |

Three decisions worth stating:

- **`TenantId` is a shadow property**, not a property on the entity classes. That left 40-odd
  entity files untouched — 40 fewer chances to get it wrong — and, more usefully, means no
  service or controller *can* set it. It is stamped once, centrally, on insert.
- **The exemption list is a deny-list.** Anything not named in it is tenant-scoped, so a
  newly added entity is isolated by default and sharing it takes a deliberate, reviewable
  decision. Opting entities in would fail open, which is how this got missed in the first
  place.
- **The filter reads a reference, not a captured value.** EF Core caches one model per
  context type, so a filter closing over a tenant value would have pinned every request to
  whichever tenant built the model first. The filter goes through `ITenantFilterSource` so
  its properties are read per query. **This was the main risk in the design, so it was
  tested directly rather than assumed** — see below.

### Exemptions, each with a reason

| Entity | Why it is not tenant-scoped |
| --- | --- |
| `Tenant` | Is the tenant; platform administration reads across all of them. |
| `ProductKey` | Licences a tenant and already carries its own `TenantId`. |
| `UserAccount` | Already has a first-class `TenantId`, so it is filtered on that rather than a second shadow column. |
| `User` | Legacy duplicate of `UserAccount`, unused by the authorization path (audit #25). |
| `Role`, `UserRole`, `RolePermission`, `ControllerAction` | Role definitions and the application's own endpoints are platform-wide; assignment is per user, and users are tenant-scoped. |
| `Municipality`, `Ward` | Public South African government geography. Several councils sit in the same municipality and ward, none of it is private, and duplicating it per tenant would be wrong as well as wasteful. |

**Assumption stated:** a tenant may own one or more traditional councils. `TraditionalCouncil`
is tenant-scoped, which supports both one-council and multi-council tenants.

### Where filtering is deliberately suppressed

Four places, all of them running with no signed-in user or legitimately spanning tenants:

- **Credential lookup in `SignInAsync`.** Unavoidable: the `tenantId` claim is only issued
  *after* credentials verify, so the user has to be found before the tenant is known.
  Without this nobody could sign in at all. The suppression covers that one read and ends
  before anything else.
- **Username uniqueness on registration.** A username is the login for the whole platform,
  so it must be unique across every tenant.
- **Startup work:** migrations, controller-action discovery, and seeding.
- **Licence housekeeping**, which runs on a timer across every tenant.

Suppression is held in an `AsyncLocal` counter, so it flows into the `ApplicationDbContext`
even though that is a different scoped instance, and nests correctly.

### Fail-safe behaviour

Saving a new tenant-scoped row with no tenant in scope and no suppression **throws** rather
than writing `TenantId = Guid.Empty`. An empty tenant would create a row the filters hide
from everyone — invisible, undeletable through the UI, and easy to mistake for data loss.
Failing loudly at the point of the mistake is better.

### Migration: `TenantIsolation`

Adds `TenantId` and an index to 45 tables (47 now carry the column, counting the two that
already had one). Hand-edited after scaffolding, because as generated it would have been
indistinguishable from total data loss: the column defaults to an empty GUID and the new
filters require a match, so **every existing row would have become invisible to everyone.**

The migration therefore backfills, driven off `sys.columns` so it covers all 45 tables
without restating them:

- Exactly one real tenant (ignoring the unlicensed sentinel) → all existing rows are
  assigned to it.
- No tenants yet → nothing to assign; no-op.
- More than one tenant → **the migration fails deliberately** rather than guessing which
  council owns the data, but only if there is data that would be orphaned, so an empty
  database still migrates cleanly.

`UserAccount` and `ProductKey` are excluded from the backfill; their `TenantId` is real and
already populated.

### Verified

| Test | Result |
| --- | --- |
| Tenant A signs in | Sees exactly its own 3 members |
| The same admin moved to tenant B, signing in again **in the same process** | Sees exactly B's 2 members and none of A's — so the filter is evaluated per request, not baked into the cached model |
| Tenant B opens one of A's members by id | Not found (302), not a 200 |
| Tenant B searches by A's ID number | Not found |
| Tenant B registers a member | Stamped with B automatically, **including its address, contact and qualification rows**, with no application code touching `TenantId` |
| Back on tenant A | Still sees only its own 3; B's new member does not appear, with 6 members in the database |
| Startup on a fresh database | Migrations, discovery and seeding all succeed under suppression |

### Still open after this phase

- **Existing production data has no tenant.** The backfill assigns it automatically only
  when exactly one real tenant exists. Check `SELECT Id, Name FROM [Authentication].[Tenant]`
  before deploying; if more than one exists the migration will stop and ask for an explicit
  assignment.
- **Cross-tenant foreign keys are not prevented.** The filters hide other tenants' rows, but
  nothing stops a deliberately crafted id from being stored as a foreign key to another
  tenant's row. The read filter means it would simply come back empty. A per-tenant
  composite key, or validation on assignment, would close it properly.
- **`TenantId` is invisible in C#**, which is the point for safety but does mean a report or
  admin screen that genuinely needs to show it must use `EF.Property<Guid>(e, "TenantId")`.
- **No UI for managing tenants or moving a user between them.** `LicenseController` covers
  licensing only.
- **The `User` / `UserAccount` duplication (audit #25) is still unresolved**, and the shadow
  FK warnings on `UserRole.UserId1` and `Opportunity.ProjectId1` remain.
- Tenant filtering is not applied to raw SQL. `ExecuteQueryAsync` and `ExecuteCommandAsync`
  on the generic repository bypass query filters by nature; nothing currently calls them.

---

## 2026-11-28 — Feature slice 3: Chief (senior traditional leader), plus a shared Person contract

Verified against a throwaway LocalDB, then dropped. **Nothing was run against the hosted
production database.**

### On the Person observation

Correct, and the entities had already drifted apart four different ways:

| | CommunityMember | Chief | Headsman | Councillor |
| --- | --- | --- | --- | --- |
| Given name | `FullName` | **none** — used `IEntity.Name` | `FullName` | `FullName` |
| ID number | `IDNumber` | `IDNumber` | **none** | `IdNumber` (different column) |
| Gender | yes | yes | **none** | yes |
| Contact | `ContactDetails` FK | none | none | inline `ContactNumber`/`Email` |

Two separate refactors hide behind the word "Person", with very different costs:

- **The behaviour** — one validator, one display-name formatter, one set of length rules.
  Cheap, no schema change beyond giving Chief a real name column. **Done in this slice.**
- **The schema** — stop duplicating people at all. A chief, headman or councillor is a
  community member who holds an office, which is exactly what
  `TraditionalCouncilMembers` already models by pointing at a `CommunityMember`. That is
  the better target than a `Person` base table, because it reuses everything the
  CommunityMember slice already fixed (ID validation, address, contact, qualification,
  tenant scoping). **Deferred**: it touches four features and live data, and it is a bigger
  change than anything done so far.

Added `IPerson` (Domain) and `PersonValidation` (Application), implemented by all four
entities. Councillor maps the shared `IDNumber` name onto its existing `IdNumber` column via
a `[NotMapped]` alias, so no live column is renamed. `Headsman` gained a nullable `IDNumber`
so a headman can be identified at all.

### Broken behaviour fixed

| Issue | Detail |
| --- | --- |
| **The whole `ChiefService` was dead code** | `IChiefService` was registered in DI and injected nowhere; `ChiefController` went straight to `_unitOfWork.Chief` with its own hand-written mapping. So the service's duplicate-ID check never ran, and **nothing validated a chief's ID number at all**. The controller now goes through the service. |
| **`Chief/Index` could not work** | It returned `View()` with no model and there is no `Index.cshtml`, so it could only fail to resolve a view — there was no way to list traditional leaders. Added the view and the action. *Verified: 200.* |
| **No AutoMapper map for `Chief` existed** | `_mapper.Map<ChiefViewModel>(chief)` would have thrown. Latent only because the service was dead — wiring the controller to the service would have broken it immediately. |
| **`Include("TraditionalCouncil")` was invalid** | `Chief` has exactly one navigation, `Headmen`; the relationship is declared on `TraditionalCouncil` pointing *at* Chief. EF throws on an unknown include, so `GetAllChiefsAsync` threw every time it was called — again latent, because nothing called it. |
| **Every chief was saved with the year 0001** | The registration form never collected `InstalledDate`, which is non-nullable. Added it, plus `AppointmentStatus`, and validation that rejects a future date. *Verified: `installed=2015-06-01`.* |
| **`ModelState.IsValid` was commented out** | Same as CommunityMember. Restored, and the form gained a validation summary so server-side errors are shown at all. |
| **Chief had no given-name field** | It stored the given name in `IEntity.Name`, the record label. Added `FullName`, with a migration that copies `Name` into it and rebuilds `Name` as a display label. *Verified: `Name=Mopeli` → `FullName=Mopeli`, `Name=Mopeli Sekhonyana`.* |
| **A missing chief returned 500** | `TraditionalLeaderDetails` threw `ArgumentNullException`; `GetChiefByIdAsync` tripped a guard clause. Both now treat not-found as the ordinary outcome it is. *Verified: 302 to the list.* |
| **Errors were returned as JSON from an HTML form post** | `BadRequest(new { Error = ... })` and `StatusCode(500, new { ... })`, so a failed registration showed the user raw JSON instead of the form with its errors. |
| **Logging silently discarded its context** | `LogError(string message, object context)` called `_logger.LogError(message, context)` — the wrong overload, treating the message as a format template and dropping the context when it has no placeholders. Same bug class as in `CommunityMembersService`. |
| **Created through the wrong repository** | `_unitOfWork.Project.CreateEntityAsync(chief)` created a chief through the *project* repository, and `UpdateChiefAsync` used `_unitOfWork.ServiceProvider`. Both only worked because the generic methods resolve the set from their own type parameter. |
| **Delete silently did nothing** | `DeleteChiefAsync` used the repository soft delete whose only mutation is commented out. Now a real deactivation — a chief owns headmen and is referenced by a council, so the row must not be removed. |
| **Double save on update** | `UpdateEntityAsync` commits internally and the service then saved again. |
| **The registration form loaded every village for nothing** | Neither `ChiefViewModel` nor `Chief` has a village, and the view never referenced `ViewBag.VillageList`. Removed. |
| **Audit fields were hardcoded `"Admin"`** | Now the signed-in user. *Verified: `by=System`, the seeded admin's name.* |
| Unsized text columns | `FullName`, `LastName`, `IDNumber`, `ClanName` sized across Chief, Headsman and Councillor; `Chief.IDNumber` indexed, since the duplicate check queries it. |

### Verified

| Test | Result |
| --- | --- |
| `Chief/Index` | 200, listing the chief with given name, surname and clan |
| Invalid South African ID | Rejected with the shared person message |
| Future installation date | Rejected |
| Valid chief | 302 to details; `FullName`/`LastName` stored separately, `Name` a proper label, real installation date, audit actor from the signed-in user |
| Duplicate ID number | Rejected — this check had never run |
| Unknown chief id | 302 to the list, not a 500 |
| Name backfill SQL | `Name=Mopeli` → `FullName=Mopeli`, `Name=Mopeli Sekhonyana` |

### Still open

- **The schema-level Person consolidation** described above. Recommended shape: Chief,
  Headsman and Councillor become office records pointing at a `CommunityMember`.
- **No edit or delete UI for chiefs**, although the service supports both.
- **`Councillor.IdNumber` is still the real column**, with `IDNumber` as a `[NotMapped]`
  alias. Renaming the column is a separate, trivial migration whenever it is wanted.
- **`Headsman.IDNumber` is empty for every existing row** and nothing collects it yet; the
  Headsman slice should add it to its form.
- **Chief has no contact details or address**, unlike CommunityMember — the consolidation
  above would give it both for free.
- `Chief.Name` for pre-existing rows is rebuilt as "given surname" without the title, while
  newly saved records include it. They converge as records are edited.

---

## 2026-11-28 — Feature slice 4: Beneficiary

Verified against a throwaway LocalDB, then dropped. **Nothing was run against the hosted
production database.**

### Broken behaviour fixed

| Issue | Detail |
| --- | --- |
| **Adding a beneficiary always failed, even when it succeeded** | Every path in the controller ended in `View(beneficiaryViewModel)` — including the success path — and there is no `Views/Beneficiary` folder. Beneficiaries are captured from the community member's details page, so the controller now redirects back there or answers with JSON. *Verified: 302 back to the member.* |
| **A member's beneficiaries could be allocated any total at all** | Nothing summed the shares, so five beneficiaries at 100% each was accepted. Shares are now checked against what the member has left, and an update excludes the beneficiary's own current share so raising 20% to 30% is checked against the other 70%. *Verified: at 91% allocated, +10% refused, +9% accepted to exactly 100.00%, a further +1% refused.* |
| **A person could only ever be one member's beneficiary** | The duplicate check was global on ID number, so once someone had been nominated by anyone they could never be nominated by anyone else — a child could not be a beneficiary of both parents. Now scoped to the member. *Verified: the same child nominated by 2 members; a duplicate by the same member still refused.* |
| **ID numbers were barely validated** | A `^\d{13}$` regex with no check digit, so an invented number passed, and because it demanded exactly 13 digits a beneficiary with a passport could not be captured at all. Now uses the shared `PersonValidation`. *Verified: a Luhn-invalid ID is refused.* |
| **A beneficiary could be saved with no share** | `PercentageShare` is `decimal?`, and a null satisfies neither `<= 0` nor `> 100` in C#, so the range check let a null straight through. Now required. |
| **There was no way to remove a beneficiary** | Neither the service nor the controller offered one, so a mistyped nomination was permanent and kept consuming the member's allocation. Added `RemoveBeneficiaryAsync` — a deactivation, so the nomination history survives. *Verified: removal took the allocation from 100% to 99%.* |
| **The view model and entity could not be mapped in either direction** | `CreateMap<BeneficiaryViewModel, Beneficiary>().ReverseMap()` had to turn the view model's flat `Address` string into an `Address` entity when writing, and fell back to `ToString()` when reading — so a beneficiary's address came back as the type name. Replaced with `BeneficiaryProfile`, which flattens `Address` and `Contact` properly; writes are field by field in the service. |
| **A meaningless mapping was registered** | `CreateMap<ICollection<BeneficiaryViewModel>, Beneficiary>()` — a collection mapped onto a single entity. Removed. |
| **`OtherNames` was hardcoded to `"N/A"`** | Whatever the form supplied was discarded. *Verified: `other=Middle` persisted.* |
| **The relationship never appeared in the panel** | The JS template read `b.relationship`, but the JSON payload only ever carried first name, surname and share. The payload now carries the id, relationship, primary flag, contact number and the share summary. *Verified: `"relationship":"Spouse"`.* |
| **Several beneficiaries of one member could all be primary** | Nothing enforced one. Setting a beneficiary primary now clears the flag on the member's others. |
| **Empty child rows on every save** | The `Address` and `Contact` records were created unconditionally, so a beneficiary captured without contact details still produced an empty address row and an empty contact row. They are now created only when there is something to put in them. |
| **Exceptions as normal control flow** | `GetBeneficiariesByMainMemberIdAsync` threw `ArgumentException` for an empty id, `KeyNotFoundException` when the member did not exist and `InvalidOperationException` on a mapping failure, and the controller carried four catch blocks to translate them. A read now returns an empty collection. |
| **An existence check loaded the whole member** | Both the add and the list path called `GetCommunityMemberByIdAsync`, which loads the member with five eager includes, to answer a yes-or-no question. Replaced with a projection of the one field actually needed. |
| **Misdirected guard and double save on update** | `Guard.AgainstNull(beneficiaryViewModel, nameof(existingBeneficiary))` checked the view model while naming the entity, so a missing beneficiary was never caught and `_mapper.Map(vm, null)` followed. `UpdateEntityAsync` also commits internally, and the service saved again. |
| **Not-found returned 500** | `GetBeneficiaryByIdAsync` tripped a guard clause and rethrew. |
| **Audit fields were always "System"** | Now the signed-in user. |
| **`PercentageShare` had no configured precision** | EF left it at `decimal(18,2)` and warned about silent truncation. Now `decimal(5,2)`, which is what a 0–100 percentage with two decimals needs. |
| Logger typed to the entity | `ILogger<Beneficiary>` rather than `ILogger<BeneficiaryService>`, so entries were filed under the wrong category. |

Also extended `PersonValidation` with a field-level `ValidateNames` overload. `Beneficiary`
is a person record but has no title, so it cannot implement `IPerson` without inventing one;
this lets it share the name and ID rules anyway. That makes Beneficiary the **fifth** person
shape in the model — it spells the given name `FirstName` (clearer than the `FullName` the
others use) and the ID `IdNumber`, which reinforces the case for the consolidation noted in
slice 3.

### Verified

| Test | Result |
| --- | --- |
| Add a beneficiary | 302 back to the member's page, record saved — previously a view-not-found error even on success |
| 91% allocated, add 10% | Refused (would total 101%) |
| Add 9% | Accepted, total exactly 100.00% |
| Add a further 1% | Refused, nothing left to allocate |
| Luhn-invalid ID | Refused |
| Member's own ID as beneficiary | Refused |
| Same child nominated by two members | Allowed — previously impossible |
| Same child nominated twice by one member | Refused |
| Remove a beneficiary | Allocation fell from 100% to 99%, 1% free |
| `BeneficiaryList` payload | Carries `allocated`, `remaining` and `items` with id, relationship, primary flag |

### Still open

- **No edit UI.** `UpdateBeneficiaryAsync` is correct and reachable, but nothing calls it —
  a beneficiary can be added and removed, not amended.
- **Shares are not required to total 100%**, only not to exceed it. Whether an incomplete
  allocation should be blocked, or just flagged, is a policy question.
- **No concurrency control on the share total.** Two simultaneous submissions can both pass
  the check and together exceed 100%, the same gap noted for payments.
- **`Beneficiary` uses a third contact shape**, `Contact`, where `CommunityMember` uses
  `ContactDetails` and `Councillor` holds the fields inline.
- **`IdNumber` is a third spelling** of the same concept, after `IDNumber` and Councillor's
  `IdNumber`.
- The entity has no `Title`, so a beneficiary cannot be addressed formally on a letter.

---

## 2026-11-28 — Feature slice 5: Headsmen / Village

Verified against a throwaway LocalDB, then dropped. **Nothing was run against the hosted
production database.**

### A regression from the Chief slice, fixed here

The Chief slice gave `Chief` a real `FullName` and repurposed `IEntity.Name` into a display
label — but **three callers still read `Name` as the given name**, so after that migration
they would each have rendered the surname twice:

| Site | What it produces |
| --- | --- |
| `VillageService.GetChiefNameByIdAsync` | the chief column on the village list |
| `CommunityMemberController` | the signatory on the employment confirmation letter |
| `TraditionalCouncilDetail.cshtml` | the chief on the council detail page |

All three now read `FullName`, via `PersonValidation.ToDisplayName` where a title is wanted.
*Verified by setting `Name` to the migrated display label and confirming the village list
renders "ChiefA Surname" three times with **zero** occurrences of "ChiefA Surname Surname",
and the council detail page likewise.*

### Headsmen — broken behaviour fixed

| Issue | Detail |
| --- | --- |
| **A state-changing action answered GET** | `AddHeadsmen` had no `[HttpPost]`, so a headman could be created by following a crafted link — and antiforgery does not apply to GET, so the global token check did not cover it. *Verified: GET now returns 405 and creates nothing.* |
| **Every error path ended in a view that does not exist** | `return View(validationResponse)` — passing a `ValidationResponse` as the model, into a `Views/Headsmen` folder that was not there. Now redirects to the setup screen it is reached from. |
| **No validation at all** | No `ModelState` check, and the service validated nothing. Now on the shared `PersonValidation`, plus checks on the chief and the appointment date. |
| **The list showed today's date for every headman** | `GetHeadsmenAsync` hardcoded `AppointedDate = DateTime.Now` in its projection, discarding the real date. |
| **Saving a headman could rewrite a chief and villages** | `Chief = headsmenViewModel.Chief` and `Villages = headsmenViewModel.Villages` attached detached graphs to the context, so a save could try to re-insert the chief or rewrite villages from stale copies. Only the foreign key is set now; villages are linked from the village side. |
| **`UpdateHeadsmen` threw `NotImplementedException`** | A headman could be created but never corrected. Implemented, with an ID-number conflict check. |
| **The select list used the wrong repository and rendered a number** | `_context.Ward.GetAllByAsync<Headsman, …>` — the ward repository — and interpolated `hm.Title` inside the projection, so the enum went into SQL as its integer and dropdowns read "3 - Tumelo Dlamini". |
| **The duplicate check was on name only** | So two different people sharing a name could never both be headmen, while the same person could be added twice under a different spelling. Now on ID number where one is supplied. |
| **The ID number was never collected** | The entity gained the column in the Chief slice but no form field existed, so every headman was stored without one. Added to the setup form. |
| **There was no way to see the headmen** | The controller had one action, and it only created them. Added an `Index` action and view. *Verified: 200, listing name, ID number, chief, appointment date and village count.* |
| `throw new Exception(ex.Message)` | Discarded the exception type and the whole stack. |
| Three unused dependencies | `IUnitOfWork`, `IHttpContextAccessor` and `IWebHostEnvironment` were all injected and never used — the last presumably from an abandoned photo upload, which is also why the form still carries `enctype="multipart/form-data"` with no file field. |
| Audit fields hardcoded | Now the signed-in user. |

### Village — broken behaviour fixed

| Issue | Detail |
| --- | --- |
| **Creating a village without a logo always failed** | `LogoUploader` dereferenced `village.LogoFile.FileName` with no null check, so the request 500'd. The logo is optional, so **every** village created without one failed. *Verified: now 302 on success.* |
| **The village code was a random number that overwrote the user's** | `Code = $"VIL{new Random().Next(100, 900001)}"`, applied unconditionally and never checked for uniqueness. The supplied code is now kept, one is derived from the name only when none was given, and either way it must be free. *Verified: "MAH" kept, a second "MAH" refused, "Tshiame" → "TSH".* |
| **Deleting a village did nothing, twice over** | It called the repository soft delete — whose only mutation is commented out — and then never called `SaveChanges` either, while reporting success. Now a real deactivation. |
| **Deactivation had no visible effect** | Even once it worked, `GetAllVillagesAsync` did not filter on `IsActive`, so a deactivated village still appeared in every dropdown built from it. *Verified: a village disappears from the community member registration dropdown once deactivated.* |
| **`GetChiefNameByIdAsync` dereferenced a null chief** | It logged a warning that the chief was not found and then read `chief.Name` anyway. Its `id == Guid.Empty` check also never fired, because `id` is `Guid?` and a null does not equal `Guid.Empty`. |
| **A blocking async call per village** | The list resolved the chief name with `GetChiefNameByIdAsync(...).GetAwaiter().GetResult()` inside a LINQ projection — a thread-starvation and deadlock risk as well as a query per row. The council and its chief are now eagerly loaded, and `VillageViewModel.ChiefNames`, which existed but was never populated by the mapper, is filled from them. |
| Unsized text columns, no unique code | `Description`, `Code`, `Region`, `LogoUrl`, `Moto` and `Name` sized; `Code` made uniquely indexed. |
| `Headsman` navigation declared non-nullable | While `HeadsmenId` is nullable, misrepresenting a village with no headman appointed. |
| `throw new Exception(ex.Message)`, no audit actor | Both fixed. |

### Upload hardening (partial)

`LogoUploader` is the upload path flagged in Phase 2, and the tenant-logo feature would
build straight on top of it. Added `ImageUpload`, shared, which treats a missing file as the
normal case and checks the size (2MB), an extension allowlist (PNG/JPG/WEBP — deliberately
**not** SVG, which is XML and can carry script) and the file's actual leading bytes, stores
under a fresh GUID rather than the caller's own file name, and creates the folder.

**Still partial:** files land under `wwwroot`, which `UseStaticFiles` serves directly. The
allowlist and content sniff mean an uploaded `.html` or `.svg` can no longer be served back
as script, but moving uploads outside the web root and serving them through a controller
remains the right destination.

### An operational consequence worth knowing

The unique index on `Villages.Code` is **filtered** (`WHERE [Code] IS NOT NULL`, which EF
generates automatically so villages with no code do not collide). SQL Server requires
`QUOTED_IDENTIFIER ON` for any insert into a table with a filtered index. EF Core always
runs with it ON, so the application is unaffected — but **classic `sqlcmd` defaults it OFF**,
so scripts or legacy tooling that insert villages will now fail with Msg 1934 until they set
it. This was hit while seeding test data.

The migration also de-duplicates existing codes before creating the index, since the old
random generator never checked for collisions, and carries a review query.

### Still open

- **No delete action on `VillageController`**, so `DeleteVillageAsync` is unreachable from
  the UI. Same for `RemoveBeneficiary`'s counterpart on headmen: there is no way to retire a
  headman.
- **No edit UI for headmen**, although `UpdateHeadsmen` now works.
- **`Headsman` has no `IEntity.Name`**, unlike every other entity, so it cannot carry a
  display label — the one place the inconsistency shows.
- **Existing headmen have no ID number** and nothing backfills it; it has to be captured.
- **`Village.FoundedDate`, latitude and longitude are unvalidated** — a founding date in the
  future or coordinates outside South Africa are accepted.
- The headmen setup form still declares `enctype="multipart/form-data"` with no file field.

---

## 2026-11-29 — Feature slice 6: BurialSite / Cemetery / DeathReport

Verified over HTTP against a throwaway LocalDB, then dropped. **Nothing was run against the
hosted production database.**

This slice covers five entities — `Cemetery`, `BurialSite`, `DeathReport`, `BurialRecord` and
`YardBurialApproval` — four services, three controllers and four views.

### A privacy leak, first

`ForekBase.Web/wwwroot/Logos/Miss Mmabatho JacobsBurialCertificate6c28a65b-….pdf` was **tracked
in git and served publicly**. `UseStaticFiles` runs before authentication, so anyone who knew or
guessed the path could download a named person's burial certificate without signing in — a death
record, with an identity number on it.

Removed from the working tree and untracked, and `.gitignore` now blocks
`ForekBase.Web/wwwroot/**/*BurialCertificate*`. `wwwroot/Logos` was already ignored, which is why
nothing flagged it: the file predates that rule, so the rule never applied to it.

**It is still in git history**, in whatever commit added it. Unlike a credential this cannot be
rotated — the only remedies are rewriting history or accepting it, and that is a decision to
take, not something to do quietly. Thirteen other tracked files sit in the same folder; they are
logos, which is what the folder is for.

### The certificate itself could never be produced

| Issue | Detail |
| --- | --- |
| **`GetBurialSiteByIdAsync` threw on every call** | Its include string was `"Cemetery,BurialRecord, BurialRecord.DeathReport,…"` — note the space. `Repository` splits includes on commas and does **not** trim, so EF was handed the path `" BurialRecord.DeathReport"` and rejected it. `DownloadBurialCertificate` is the only caller, so the certificate download was broken outright. Both read methods now share one `PlotIncludes` constant. *Verified: the plot detail page returns 200, and the certificate path now assembles its whole graph in a single query.* |
| **A home burial could never get a certificate** | The action ran `Guard.AgainstEmptyGuid(burialSiteId)`, which throws — and `BurialRecord.BurialSiteId` is nullable precisely because a yard or private-farm burial has no plot. *Verified: a home burial now reaches the renderer; the certificate prints "Place of Burial: Home" in place of the cemetery and plot rows.* |
| **Seven guards, each an unhandled exception** | No death report, no funeral parlour on file, a village with no council — every one produced a 500 error page rather than a message, and the clerk could not tell which piece was missing. Each is now either optional or a specific message. *Verified: a member with no death report gets "There is no death report for this member, so no certificate can be issued."* |
| The deceased's name went into the download filename unsanitised | Now stripped of path and header-unsafe characters. |
| `Layout` was not suppressed | `PdfService` finds the view with `isMainPage: false`, so `_ViewStart` never runs there — but the `GetBurialCertificate` action renders it as a main page, so the same document came out wrapped in the site navigation in a browser and bare in the PDF. `Layout = null` now, so both agree. |
| Dates printed `00:00:00` | They are `DateTime`, written raw. Formatted now. |
| The cemetery row printed unconditionally | A burial with no cemetery read " (Village: Mahlakeng)" — a bracket with nothing before it. |

`PdfService` also **rendered every PDF twice**: `var pdfDocument = renderer.RenderHtmlAsPdf(…)`
was assigned, discarded, and then the same render repeated on the `return`. Two headless Chrome
passes and two charges against the IronPDF licence per document, and the discarded one was the
only one without the footer, because the footer options were set between them.

**IronPDF still blocks the download.** The trial key has expired, so the renderer throws
`LicensingException` — pre-existing and a buy-or-replace decision. The difference is that the
failure is now caught, logged with the real exception and redirected with a message rather than
surfacing as a 500.

### Death reports — the aggregate was written in three places

`AddDeathReportAsync` saved the report, then `MarkPlotSoldAsync` saved the plot in its own
`SaveChanges`, then **the controller** fetched the member, set `IsDeceased` and saved a third
time — discarding the result without checking it. A failure anywhere after the first save left a
death report for a member still recorded as living, with the plot still on offer, and the screen
still said "Successfully Logged".

The report, its burial record, the deceased flag and the plot status are now one `SaveChanges`.
*Verified: one report, one burial record, `IsDeceased = 1`, plot status `Sold`, every audit
column stamped with the signed-in user.*

| Issue | Detail |
| --- | --- |
| **The entity graph was built from posted entities** | `CreateDeathReportEntity` assigned `CommunityMember = viewModel.CommunityMember`, `BurialSite = viewModel.BurialSite`, `ServiceProviders = viewModel.ServiceProviders` and — on the nested burial record — `DeathReport = viewModel.DeathReport`, a second death report. All four were public settable properties on the view model, so a request could hand the change tracker its own rows under those names. Only foreign keys are set now, and the two navigations the screens genuinely read are `[BindNever]`. *Verified: a post carrying `CommunityMember.Id`, `CommunityMember.FullName=HACKED`, `BurialSite.PlotNumber=HACKED-PLOT` and `BurialRecord.Name=HACKED-RECORD` alongside a valid report left the member count at 4, changed no name and no plot number, and still logged the legitimate report.* |
| **`UpdateDeathReportAsync` operated on a `BurialSite`** | It loaded `_context.BurialSite.GetEntityAsync<BurialSite>(c => c.Id == deathReportViewModel.Id)` — a plot whose identifier equals the *death report's* — mapped a `DeathReportViewModel` onto it and saved that. No such plot exists, so the guard threw and every attempt came back as a generic error: the method had never worked. Rewritten against `DeathReport`, including freeing the old plot and taking the new one when a burial moves. |
| **The duplicate check disagreed with the database** | The service looked for member **and** date; the table has a unique index on the member alone. A second report for the same person on a different date passed the application check and then came back as a raw constraint violation. *Verified: refused with "That community member is already recorded as deceased."* |
| **Nothing validated anything** | `ValidateDeathReportViewModel` existed and was **never called**, and `GetBurialSiteAsync` was a second unused private method. Both dates were optional on the form, so an unset date reached `datetime2` as 0001-01-01. *Verified refusals: burial before death; a date of death in the future; a date of death before the date of birth; a plot that already holds a burial.* |
| **A plot was required for every preference** | The form marked `BurialSiteId` `required`, so a Home or PrivateFarm burial could not be submitted at all. The select is now toggled by the preference in the browser, and `ResolvePlotAsync` applies the same rule on the server — and **ignores** a plot posted for a non-cemetery burial rather than storing it. *Verified: a Home burial and a PrivateFarm burial both save with `BurialSiteId = NULL`, and the plot posted with the farm burial stayed Available.* |
| **`GetAllDeathReportsAsync` loaded bare rows** | No includes, so every report came back with no deceased, no plot and no parlour — a list of dates — in no particular order. Now eagerly loaded and sorted most recent death first. |
| **`GetDeathReportByCommunityMemberIdAsync` threw when there was no report** | `Guard.AgainstNull` on the normal state of a living member. Returns null now. |
| `Delete` reported success and changed nothing | The repository soft delete, whose only mutation is commented out — the same defect as Village and Beneficiary. Replaced by a real **withdrawal**: it deactivates the report and its burial record, lifts the deceased flag and frees the plot, since the point of withdrawing is that the person is not dead. *Verified: all four, in one save.* |
| Success was logged before the result was checked | `LogInformation("Successfully created…")` ran above the `IsError` test. |

### Death reports could not be seen at all

`GetAllDeathReports` returned `View(deathReports)` into a `Views/DeathReport` folder that **did
not exist**, so the only action that could list them threw on every request. Once a death was
logged there was no way to see it again anywhere in the application. `GetDeathReportById` fetched
a report, threw it away and redirected.

Added `Views/DeathReport/GetAllDeathReports.cshtml` — deceased, ID number, village, both dates,
place of burial, type, parlour, a certificate link and a withdraw button. *Verified: 200, four
reports listed with names and ID numbers, ordered 04 → 01 November, and three after a
withdrawal.*

### Cemeteries

| Issue | Detail |
| --- | --- |
| **Every successful registration ended in a 404** | `return RedirectToAction(nameof(cemeteryViewModel))`. `nameof` on a *parameter* yields the string `"cemeteryViewModel"`, so the clerk was sent to `/Cemetery/cemeteryViewModel` with no indication the cemetery had in fact been saved. *Verified: that URL returns 404; the action now redirects to the cemetery list.* |
| **The failure path had no view either** | `return View(cemeteryViewModel)` looks for `Views/Cemetery/CreateCemetery.cshtml`, which does not exist. And the reason was replaced by a fixed "Error: Registration failed.", so the clerk was never told the name was taken. |
| **A cemetery name was unique across every village** | So two villages in one council could not each have a "Community Cemetery": whichever came second was rejected as a duplicate. Scoped to the village, which is what the new unique index covers. *Verified: the same name is accepted in a second village and refused in the same one.* |
| **The update path skipped validation entirely** | A rename onto a name already in use reached the index as a raw error. |
| **`IsActive` had no default** | It defaulted to `false` while every sibling entity defaulted to `true`, so a cemetery created by any path that did not set the flag was born inactive and invisible. |
| **Nothing checked capacity, dates or the village** | A cemetery could be established in the future, carry a negative size or fee, or point at a village that does not exist. *Verified: "A cemetery cannot be established in the future."* |
| **`PlotsAllocated` was never maintained** | A denormalised counter holding whatever was typed on the form. `BurialSiteService` keeps it in step now, and the screens show counts derived from the plot rows instead. *Verified: 3 after three plots, 2 after one was deactivated.* |
| **Four of the five service methods were unreachable** | The controller had one action, and it only created cemeteries. Added a list screen and a deactivate action. |
| Delete reported success and changed nothing | Now a real deactivation, which is the only safe answer: the row is the parent of its plots, which cascade, and those plots carry the burial records. *Verified: deactivated, gone from the cemetery dropdown, and idempotent.* |

### Burial plots

| Issue | Detail |
| --- | --- |
| **The configuration screen offered sold plots** | Every plot in the council, sold ones included, ordered by plot number *descending*. A clerk could pick an occupied plot and only learn of it when the unique index refused the save. `GetAvailableBurialSitesAsync` now lists free plots only, ascending, labelled with cemetery, section and price. *Verified: a sold plot disappears from the dropdown.* |
| **The plot list showed a guessed section** | The view inferred it from the first letter of the plot number — A meant children, B adult, C VIP — while `BurialSite.Section` is a stored column the capture form collects. Plot "A-001" recorded as VIP was listed under Children. *Verified: A-001 now groups under VIP, A-002 under Adult, B-001 under Child.* |
| **The page was titled after one cemetery** | `sites.FirstOrDefault()?.Cemetery?.Name`, while the list holds plots from every cemetery. Now named when there is one, counted when there are several. |
| **Nothing validated the plot number or the cemetery** | A blank plot number reached a non-nullable column; a stale cemetery identifier surfaced as a foreign key violation — both under the same generic message. |
| **Capacity was never enforced** | Plots could be created indefinitely past `TotalCapacity`. *Verified: the fourth plot in a cemetery of capacity 3 is refused with "is full: all 3 plots have been created."* |
| **The update path skipped the duplicate check** | *Verified on the add path: "Community Cemetery already has a plot A-001."* |
| **Deleting an occupied plot failed on the foreign key** | `BurialRecord.BurialSiteId` has no cascade, so a real delete threw and surfaced as a generic error. Refused with a reason now, and there was no action reaching the method at all. *Verified: an occupied plot is refused, a free one is deactivated and the cemetery counter decremented.* |
| `MarkPlotSoldAsync` returned a bare task and threw through its guards | A caller could not tell a plot that was already sold from one that was not there. It returns an outcome now, and the plot a burial uses is marked inside the death report's own save instead. |

### Schema

`BurialFieldLengthsAndIndexes` sizes 28 `nvarchar(max)` columns across the five tables, drops
`BurialSite.PlotNumber` from the `nvarchar(450)` SQL Server falls back to for an unsized indexed
column to `nvarchar(40)`, makes `Cemetery.Name` required, and adds four indexes.

Two things worth knowing:

- **EF scaffolded a migration that would have failed.** `PlotNumber` is the second column of
  `IX_BurialSite_CemeteryId_PlotNumber`, and SQL Server refuses to alter a column an index
  depends on. EF did not scaffold the drop, because the index definition itself is unchanged, so
  the migration would have stopped on the alter. Hand-edited to drop and recreate it, in both
  `Up` and `Down`.
- **`YardBurialApproval.DeathReportId` is now uniquely indexed.** The inverse navigation on
  `DeathReport` was commented out, which made the relationship one-to-many: one death could carry
  any number of contradictory approval decisions. The navigation is restored.

The migration prepares its own data before each constraint — filling missing cemetery names from
the village, trimming and de-duplicating names within a village, truncating and de-duplicating
over-long plot numbers — and carries five review queries in its class remarks. `Cemetery.IsActive`
is deliberately **not** backfilled: whether a given cemetery is closed is a question for the
council.

### Smaller things

- `MappingProfiles` had four bare `ReverseMap()` registrations for this aggregate, mapping every
  like-named member in both directions, so a view model carried the entity navigations back onto
  a tracked entity and the views walked the graph themselves. Replaced by `BurialProfile`, which
  flattens the read direction and ignores identifiers, audit columns, status and navigations on
  the write direction.
- The view models exposed whole entities as bindable properties: `DeathReportViewModel` held
  five. The two the screens read are `[BindNever]`; the rest are gone, along with the unused
  `BurialRecordId` and `DeathReportId`.
- `ValidationResponse.Message` is set by **neither** constructor, so every
  `_logger.LogError("…: {ErrorMessage}", response.Message)` in this slice logged null. All read
  `ErrorDescription` now.
- The three metric tiles on the configuration screen read `ViewBag.CemeteryCount`,
  `ViewBag.BurialSiteCount` and `ViewBag.DeathReportCount`, none of which anything set, so all
  three read "--" on every visit. *Verified: 2 / 3 / 3.* The fourth tile is the yard-burial count
  and still reads "--", because that workflow does not exist.
- The member dropdown came from `GetAllCommunityMembersAsync`, which loads every member with
  their address, qualification and contact rows to build one list. It uses the projection built
  for selection instead.
- `IRepository` gained `CountAsync<TEntity>`. There was no way to count without materialising
  every row through `GetAllAsync`.
- No controller in this slice checked `ModelState`, so the view-model annotations were enforced
  only in the browser. All three do now, and the first message survives the redirect.
- The seeded bootstrap administrator's `Name` was "System", which is also the fallback used when
  nobody is signed in — so audit rows could not tell the bootstrap administrator apart from an
  unattended write. Now "Bootstrap". This is in my own Phase 1 seeder; it only affects new
  deployments, since the seeder is idempotent.

### Still open

- ~~**`YardBurialApproval` has no workflow.**~~ Entity, table, repository and unit-of-work
  property existed; there was no service, no controller and no view, and the modal on the
  configuration screen said so in as many words. Meanwhile `eBurialPreference.Home` was offered
  and a home burial recordable with no approval step behind it. **Closed by slice 7 below.**
- **IronPDF blocks every certificate.** Buy a key or replace the renderer.
- **`eBurialPlotStatus` has no "Occupied".** A plot holding a burial is marked `Sold`, which is
  the closest of the three values but conflates a sale with an interment.
- **No edit UI** for a cemetery, a plot or a death report, although `UpdateCemeteryAsync`,
  `UpdateBurialSiteAsync` and `UpdateDeathReportAsync` all work now.
- **An unset date gives a binder message, not the annotation's.** `DateOfDeath` and `BurialDate`
  are non-nullable `DateTime`, so an empty field is rejected by the model binder as "The value ''
  is invalid." before `[Required]` runs. Refused either way, but the wording is poor; making them
  nullable on the view model is the fix.
- **A burial is not restricted to the deceased's own village.** Deliberate — families do bury
  across villages within a council — but it means nothing stops a clerk choosing a plot in an
  unrelated village.
- **`GetAllBurialSitesAsync` and `GetAllDeathReportsAsync` are unpaged.** Fine at a council's
  scale, not at a province's.
- The burial certificate's logos are referenced as `~/Logos/…`. IronPDF renders the HTML with no
  base URL, so they almost certainly do not resolve in the PDF — unverifiable while the licence
  blocks rendering.

---

## 2026-11-29 — Feature slice 7: Yard burial approvals

Verified over HTTP against a fresh throwaway LocalDB, then dropped. **Nothing was run against
the hosted production database.**

This is the piece slice 6 left open: a burial outside a council cemetery was recordable with no
approval behind it, because the approval workflow did not exist.

### What was there

`YardBurialApproval` had an entity, a table, `IYardBurialApprovalRepository`, a repository
implementation and an `IUnitOfWork.YardBurialApproval` property — and **nothing ever wrote a
row**. There was no service, no controller and no view. The burial configuration screen had a
"Yard Burial" button and a "Review" button, both of which opened a modal whose entire body read:

> Placeholder – implement request list, approval workflow & compliance checks (reason, spatial
> permission).

The metric tile beside it read `ViewBag.YardBurialPending`, which nothing set, so it showed
"--" — the one tile still doing so after slice 6 filled the other three.

### What it does now

A death report that records a burial **not in a council cemetery** raises a request in the same
`SaveChanges` as the death report itself. That is deliberate: raising it from a separate screen
would leave the same gap open, where a burial outside a cemetery exists with no decision attached
to it.

| Step | Behaviour |
| --- | --- |
| **Request** | Raised automatically for `Home`, `PrivateFarm` and `Other` — anything that is not a council cemetery. A reason is required; the form shows the field only for those preferences and `DeathReportService.ValidateCore` applies the same rule, so a direct post cannot skip it. *Verified: a home burial with no reason is refused with "A burial outside a council cemetery needs a reason, which the council has to approve."; the same report with a reason saves, and raises one Pending request — two death reports, one approval, because the cemetery burial needs none.* |
| **Queue** | `/YardBurialApproval/Index`, pending first and then by planned burial date, with filter chips per status. A pending request whose burial date has already passed is called out in red: that is the failure the queue exists to prevent. *Verified: 200, "1 awaiting a decision", the deceased, the reason and both decision controls.* |
| **Approve** | Optional note. *Verified with a note and without one; both allowed.* |
| **Reject** | A reason is **required** — a family told only "rejected" has nothing to act on. *Verified: refused without one, recorded with one.* |
| **Decided once** | A decision is only taken from `Pending`. *Verified: a second decision is refused with "That request was already rejected by Bootstrap."* |
| **Audit** | `ProcessedBy` and `ProcessedDate` are written, and `ProcessedBy` is kept apart from `ModifiedBy` because any later edit overwrites that — losing the one fact an approval record exists to hold. *Verified: status, comment, decision-maker and timestamp all stored.* |
| **Withdrawal** | Withdrawing a death report deactivates its request, so a decision is not left in the queue for a death that is no longer recorded — while the decision itself stays on the row. *Verified: an **approved** request survives as Approved with `IsActive = 0`, drops out of the queue, and a further decision on it is refused with "That yard burial request belongs to a withdrawn death report."* |
| **Visibility** | The death report list carries a status badge beside the burial preference, linking to the queue. *Verified: three badges for the three non-cemetery burials, none for the cemetery burial.* |
| **Metric tile** | Now the pending count. *Verified: 0 once all three were decided.* |

Both placeholder buttons are now links to the real screen, and the modal is gone.

### Schema

`YardBurialApprovalWorkflow` adds two nullable columns and one index:

- `RequestReason` (`nvarchar(800)`) — what the family is asking for and why. The entity only had
  `Comments`, which is the decision-maker's note; there was nowhere to record the request.
- `ProcessedBy` (`nvarchar(100)`) — who decided.
- `IX_YardBurialApproval_ApprovalStatus` — the queue filters on it.

**No data preparation.** Both columns are nullable and the table has never held a row, which the
migration's remarks say and give a query to confirm. The unique index on `DeathReportId` that
makes this one decision per death came in slice 6, from restoring the inverse navigation.

Existing non-cemetery burials get **no retrospective request**. They were recorded before the
council had anywhere to record a decision, and inventing a pending request for a funeral that has
already happened would put work in the queue nobody can act on. The migration carries the query
that lists them, if the council wants to review them by hand.

### Smaller things

- `YardBurialApprovalRepository.Update` calls `SaveChangesAsync` itself, which commits whatever
  else is tracked on the same context. The service does not use it — it goes through
  `UpdateEntityAsync` and the unit of work. The method is left in place with that noted on it,
  since it is public API nothing else calls.
- That file was also missing its opening `// <copyright>` line, so the header read as a stray
  closing tag.
- The view model is flat throughout, with no entity navigations exposed at all. The mapping is
  hand-written rather than put through AutoMapper: the interesting fields are three navigations
  deep and every one is optional, so the null handling is the whole job.
- The queue is sorted in memory, not in SQL. The burial date lives on the burial record, one
  table further down, and ordering across that in the query would force the sort into a join the
  filter does not need.

### Verified incidentally

Every approval row carries the real tenant identifier; none has `Guid.Empty`. Tokenless decision
posts return 400 and a GET on a decision action returns 405. Zero unhandled exceptions across the
whole run.

### Still open

- **A decision cannot be reversed.** `eYardBurialApprovalStatus` has Pending, Approved and
  Rejected and no state for a reopened request, and reversing a compliance decision is not
  something the council has asked for. Correcting one means withdrawing the death report.
- **Changing the reason after a decision does not reopen it.** The update path accepts a
  corrected reason on a decided request and leaves the decision standing.
- **The update path is unreachable from the UI.** Moving a burial into or out of a cemetery
  raises or retires the request correctly in `UpdateDeathReportAsync`, but there is no edit
  screen for a death report, so that path could not be exercised over HTTP — it is code I have
  read and not behaviour I have watched.
- **Nothing tells anyone.** A decision lives on the screen; there is no notification to the
  family, the clerk or the funeral parlour, although the project has both SMS and email settings.
- **No consent or spatial check is modelled.** The placeholder named "spatial permission" and I
  have deliberately not invented fields for it: what a council actually requires before allowing
  a burial on private land is a question for the council, not something to guess at in a schema.
- **A pending request does not block anything.** The burial can be recorded as having happened
  while the decision is outstanding; the queue only flags that the date has passed.
- **The queue is unpaged**, like the other burial lists.
- A bare `/YardBurialApproval` returns 404 while `/YardBurialApproval/Index` returns 200. That is
  the application's route template — `{controller=Auth}/{action=SignIn}/{id?}` has no `action`
  default — so every controller behaves this way, `/Headsmen` included. The tag helpers emit the
  explicit path, so nothing in the UI is affected; changing the template would affect every
  controller and is not this slice's business.

---

## 2026-11-29 — Feature slice 8: Plot

Verified over HTTP against a fresh throwaway LocalDB, then dropped. **Nothing was run against
the hosted production database.**

Six entities, five services, five repositories, two controllers and three views.

### A hypothesis of mine that turned out to be wrong

I expected `GetPlotsForSelectAsync` to be throwing, and with it the whole plot management
screen. The projection composed its display text inside the `Select` that EF translates to SQL,
and called `Status.GetDisplayName()` — an extension method over `Enum` that reads a display
attribute by reflection, which EF cannot translate.

**I restored the original expression, rebuilt, and hit the screen: it returns 200.** EF falls
back to evaluating the untranslatable part of a projection on the client, so the query works —
it just materialises each plot and its ward in full to build one string per row. The dropdown
read `MAH-OLD-12 <<Ward 7>>: [Vacant]`, and for a plot with no ward captured, `<<Ward >>` with
nothing in it, because reading `p.Ward.Number` through a null ward gives null rather than
throwing.

So the rewrite is a real improvement — five columns instead of two whole entities, readable text
including the village, a missing ward handled, and deactivated plots excluded, which the old
filter did not do — but it did not fix a crash, and I would have written that it did.

### Two controllers on one route

There were two classes named `PlotController`: the real one, and a thirteen-line stub in a
`PlotHandler` folder whose single action rendered a static `PlotRegistration` view. MVC names a
controller by its class, so both answered to `/Plot`.

This did not break anything — route matching is per controller *and* action, and no action name
was shared — but it meant a second registration screen nothing linked to, in a second folder,
and any new action added to either one could silently collide with the other. The stub and its
view are gone.

### What could not work

| Issue | Detail |
| --- | --- |
| **The plot number was thrown away** | `AddPlotAsync` checked `plotViewModel.PlotNumber` for duplicates and then overwrote it with `$"P-{yyMMdd}-{Random.Next(1000, 9999)}"` — so the duplicate check validated a value that never reached the database, and the number that did was never checked at all. A fresh `Random` seeds from the clock, so two plots created in the same tick got the same number, and there was no unique index to catch it. The form's own "Plot Number" field and its generate button had no effect whatever was typed in them. *Verified: a typed number is kept; a blank one derives `MAH-0001` from the village code; a duplicate in the same village is refused; the same number in another village is allowed.* |
| **The duplicate check was scoped to the ward** | While a plot belongs to a village — `VillageId` is required and `WardId` is not. Two plots with the same number in one village but different wards both passed, and for ward-less plots the check compared `null == null` and grouped every one of them together. Now scoped to the village, which is what the new unique index covers. |
| **`UpdatePlotAsync`'s null guard checked the wrong thing** | `Guard.AgainstNull(plotViewModel, nameof(existingPlot))` — it guarded the view model, which the line above had already established was not null, while naming the entity in the message. A plot that did not exist went straight into `_mapper.Map(viewModel, null)` and came back as a generic error. |
| **Size was effectively unvalidated** | `plotViewModel.Size <= 0` is false when `Size` is null, so a plot with no size passed, and nothing capped it at the top end. *Verified: zero is refused, 2 000 hectares is refused, and no size at all is still accepted, because size is genuinely optional.* |
| **Nothing checked the village or the ward existed** | A stale identifier surfaced as a foreign key violation under a generic message. *Verified: both are now named.* |
| **A new plot could be born allocated** | The view model carries both a status and a member identifier and the mapper wrote both, so a plot could be created already assigned to a member while its status still read Vacant. |
| **Delete reported success and changed nothing** | The repository soft delete, whose only mutation is commented out — the fifth slice in a row to hit this. Now a real deactivation that refuses a plot with occupants. *Verified both ways.* |

### Assigning a plot was written in two saves

`AddPlotOccupantAsync` wrote the occupant, a history snapshot and a transaction in one save, then
updated the plot in a **second** save whose result nothing checked — so a failure there left an
occupant on a plot still recorded as Vacant, with nobody allocated, and the screen said it had
succeeded. The second save also went through `GetPlotByIdAsync` → whole view model →
`UpdatePlotAsync`, a full round trip of every field to change two of them.

All four now go in one `SaveChanges`. *Verified: the plot moves to Assigned with the member set,
the occupant is primary, history reads "Allocated to Alice Mofokeng", and the transaction is an
Assignment — every row stamped with the signed-in user.*

**The hand-written rollback was worse than useless.** On a failed save it walked the three
entities calling the repository soft delete, which marks each one `Modified` rather than deleting
it, and then called `SaveChanges` — asking SQL Server to UPDATE rows that had never been
inserted. That threw, was caught, and logged "Failed to save rollback changes". All three
entities were in the same save as the failure, so there was nothing to roll back in the first
place. One save needs no rollback, and it is gone.

| Issue | Detail |
| --- | --- |
| **Nothing enforced one primary occupant per plot** | The only check was that the same member was not added twice, so a plot could carry any number of occupants all flagged primary, and `Plot.CommunityMemberId` ended up pointing at whichever was written last. Now enforced in the service *and* by a filtered unique index. *Verified: a second Owner is refused by name — "Plot MAH-0001 is already held by Alice Mofokeng" — while the same person as a Dependent is allowed.* |
| **A primary occupancy could never be released** | `DeletePlotOccupantAsync` did nothing, so the plot stayed Assigned to a member who no longer occupied it and no new owner could be recorded. Ending it now frees the plot, records the release in history, and had no action reaching it either way. *Verified: the plot returns to Vacant with nobody allocated, history records "Occupancy ended; plot released", and a new owner can then be assigned.* |
| **Nothing checked the plot or the member** | An occupancy could be recorded against a deactivated plot, or a deceased member. Both refused now. |
| **The dates went unchecked** | *Verified: an occupancy cannot end before it starts.* |
| **The occupant list did not exist** | Nothing reached `GetAllPlotOccupantsAsync`: an occupant could be recorded and never seen again. Added `GetAllOccupants` with a view. *Verified: 200, two occupancies, with the primary and the role marked.* |

### Over-posting, again

Every plot view model exposed entities as settable properties — `PlotViewModel` had six
(`Village`, `Ward`, `CommunityMember` and three child collections), and the others had `Plot`,
`Owner`, `FromOwner` and `ToOwner`. `AddPlotAsync` mapped the whole view model onto a new `Plot`,
so a crafted post could hand the change tracker its own village, ward, member, transactions,
documents and history.

Worse, `AssignPlotToMember` took a `PlotOccupantAuditTrailViewModel` — a wrapper holding four
nested view models, of which exactly one was read — and dereferenced `model.PlotOccupantViewModel`
without checking it, so a post that omitted the prefix threw a `NullReferenceException`, while a
crafted one could reach all four models at once. The action takes the occupant alone now, the
form posts flat names, and the wrapper is deleted.

The five bare `ReverseMap()` registrations are replaced by `PlotProfile`, which flattens the read
direction and ignores identifiers, the plot number, the status, the allocated member, the audit
columns and every navigation on the write direction.

### Dead code removed

- **`PlotAllocation`** — a 106-line entity with no `[Table]`, no `IEntity`, no `DbSet` and no
  table. It duplicated what `PlotOccupant` and `PlotTransaction` do, with `Status` as a string
  defaulting to `"Pending"` where every sibling uses an enum. Nothing referenced it.
- **`PlotOccupantAuditTrailViewModel`** and the `PlotRegistration` view, as above.
- **Four namespaces in one folder.** `ForekBase.Application.Service.VillagePlot`,
  `.VillagePlotDocument`, `.VillagePlotOccupant` and `.VillagePlotTransaction` — with two
  interfaces in the odd ones and their implementations in the main one, which is why `Program.cs`
  carried a using for each. All `VillagePlot` now.
- The plot form's `enctype="multipart/form-data"` with no file field, the same stale artifact the
  headmen form had.
- The generate-number button built `P-${plotVillage.value}-${plotWard.value}-${random}` from the
  select *values*, which are GUIDs — a ninety-character string of two GUIDs and a random number,
  which the service then discarded anyway. It clears the field now, so the server derives the
  number.

### Schema

`PlotFieldLengthsAndIndexes` sizes 22 `nvarchar(max)` columns, makes `Plot.PlotNumber` and
`PlotDocument.FilePath` required, gives `PlotTransaction.Amount` an explicit `decimal(18,2)` —
EF had been warning that values would be silently truncated — and adds seven indexes, including:

- `IX_Plot_VillageId_PlotNumber`, unique
- `IX_PlotOccupant_PlotId_CommunityMemberId`, unique
- `IX_PlotOccupant_PlotId_Primary`, unique and filtered on
  `[IsPrimaryOccupant] = 1 AND [IsActive] = 1`

The migration prepares its own data before each constraint — naming plots that have no number
from the village code, trimming and de-duplicating numbers within a village, deactivating
document rows whose path is missing, collapsing duplicate occupancies and demoting all but the
earliest primary occupant — and carries five review queries in its class remarks.

The filtered index brings the `QUOTED_IDENTIFIER ON` caveat with it, as the one on
`Villages.Code` does: EF Core always sets it, classic `sqlcmd` does not, so seed scripts that
insert occupants will fail with Msg 1934 until they do.

### Still open

- **`Plot.CommunityMemberId` duplicates `PlotOccupant.IsPrimaryOccupant`.** Both record who holds
  a plot. They cannot drift now — `PlotOccupantService` is the only thing that writes either, and
  it writes them together — but one of them should go, and the one to keep is the occupant row,
  because it carries the dates.
- **The `Inherited` occupant role is still refused.** Inheritance means moving a plot from a
  deceased member to an heir, which is a transfer with its own rules the council has not
  specified. The refusal now says what to do instead.
- **`PlotDocument` has no upload path.** The service takes a `FilePath` string and nothing
  produces one: there is no `IFormFile` anywhere in the plot code, no controller action, and no
  view. The whole document surface is unreachable. `ImageUpload`, written in the Headsmen slice,
  is the groundwork, but documents are PDFs rather than images, so it needs widening first.
- **`PlotTransactionService` and `PlotHistoryService` are unreachable too.** Both are registered
  and neither has an action behind it. History is only ever written by `PlotOccupantService`, and
  transactions only as a side effect of an assignment — so a sale, transfer, dispute, merge or
  subdivision cannot be recorded at all, although `ePlotTransactionType` names all five.
- **No edit UI for a plot**, although `UpdatePlotAsync` works.
- **`Plot.Size` is a `double`.** For land area a `decimal` would be right; changing it is a
  schema change on a column that already holds data, so it is left alone and noted.
- **The plot and occupant lists are unpaged**, like the burial lists.
- A bare `/Plot` returns 404 while `/Plot/Manage` returns 200 — the application's route template
  has no `action` default, so every controller behaves this way. Noted in slice 7.

---

## 2026-11-29 — Module 01 specification received

The Plot Management specification arrived after slice 8 was committed: 100 requirements. They are
assessed line by line against the code in **[REQUIREMENTS-PLOT.md](REQUIREMENTS-PLOT.md)**, with a
phased build order.

The short version: **17 done, 20 partial, 63 missing.** The eight slices so far made the plot
register correct and safe; the specification is mostly about the things that are not there at all —
applications, approvals, transfers, succession, disputes, certificates, plot-level finance,
reporting, and jurisdictional access control.

Two things in that document matter beyond the Plot module, because they are defects in code that
is already live:

- **`CommunityMemberLevy` cannot prevent a duplicate charge.** It has a `DueDate` and a
  non-unique index on `(CommunityMemberId, LevyId)`, and no billing-period column, so the same
  levy can be raised against the same member any number of times. That is requirement 62, and it
  is a bug in the finance module I reviewed in slice 2 and did not catch.
- **The notification pipeline is dead.** `SmtpEmailSender` and `WinSmsMessageSender` exist and are
  registered, and no feature uses either. `SystemNotificationService` subscribes to a
  `LandAssignedEvent` that nothing publishes, and its handler files the notification under the
  title "Levy Payment" and drops the plot number, because it calls `string.Format` with a format
  string containing no placeholder.

Neither is fixed here. Both are recorded so they are not found twice.

---

## 2026-11-29 — Module 01 Phase A: core plot data

Verified over HTTP against a fresh throwaway LocalDB, then dropped. **Nothing was run against
the hosted production database.**

Closes requirements 4, 6, 8, 12 and 13; moves 3 and 11 forward. The matrix in
[REQUIREMENTS-PLOT.md](REQUIREMENTS-PLOT.md) now reads 22 done, 18 partial, 60 missing.

### A correction I had to make twice

My assessment said `Plot` needed its own `HeadmanId`, on the reasoning that deriving the headman
through the village "breaks as soon as a village has more than one headman". Reading
`Village.HeadsmenId` — one nullable foreign key, with `Headsman.Villages` as the inverse — I then
reversed myself mid-build and decided a village has exactly one headman, so no column was needed.

Both of those were wrong, and the council corrected each in turn:

1. **A village can have more than one headman**, by size and subdivision. So the model is wrong,
   not my first reading of the requirement.
2. **A plot does not need its own headman.** It falls under a jurisdiction. The jurisdiction is
   structural — the plot sits in a village, the village has its headmen — and recording a headman
   per plot would be recording the same fact in two places.

So: no `Plot.HeadmanId`. The headman is derived from the village and surfaced as a **list**, so
the display and the eventual filter do not need rework once the cardinality is fixed. I added the
column, then removed it again; the net change is nothing on the entity, which is the right answer.

**What is still blocked.** `Village.HeadsmenId` can only ever hold one headman, so the derived
list can only ever have one entry. Expressing several needs the Village-to-Headsman relationship
turned into a join table — a Village-module change with its own migration and backfill, not
something to fold into a plot phase. Requirements 3, 25, 85, 88 and 91 wait on it. **This is the
next thing worth doing**, because jurisdictional access control is built on it.

### What was added

| Requirement | What it is now |
| --- | --- |
| 4 — size, dimensions, location, description | `LengthMetres` and `WidthMetres` beside the existing `Size`, and `LocationDescription` separate from `Description`: one is how to find the plot, the other is about the plot. |
| 6 — coordinates and boundaries | `Latitude` and `Longitude`, refused unless given as a pair — a lone latitude puts the plot on the prime meridian, which is worse than having none. A map link is derived the way `Village.GoogleMapsUrl` already does it. The boundary is an ordered list of beacons in a new `PlotBoundaryPoint` table. |
| 8 — update plot information | `Views/Plot/Edit.cshtml`. `UpdatePlotAsync` had worked since slice 8 with nothing reaching it. |
| 12 — reserve a plot | Vacant and active plots only, for a living active member, with a required end date capped at a year. |
| 13 — release a reservation | Back to Vacant, reservation cleared, recorded in history. |
| 11 — view by status | `Reserved` **appended** to `ePlotStatus`. Occupied is derived, not stored. |

### Three decisions worth recording

**The boundary is beacons, not geometry.** A SQL Server `geography` polygon would mean adding
NetTopologySuite to every project, and it does not match how a boundary arrives: a surveyor hands
over numbered beacons with coordinates, which is what a council records and reads back. The
beacons carry an optional surveyor reference, are renumbered from one on every save so a caller
cannot leave a gap, and are covered by a unique index on `(PlotId, Sequence)`. Three is the
minimum that encloses anything; fewer is a mistake, not a boundary.

**`Reserved` is appended to the enum, never inserted.** The value is stored as its ordinal, so
putting it anywhere but the end would silently reinterpret every existing row — Assigned would
read as Reserved, UnderDispute as Assigned, and so on down the list.

**Occupied is derived, not a status.** The specification asks to view allocated and occupied
plots separately, and they are separate: a plot can be allocated to a rights holder who does not
live on it. Holding that as a second value on `Plot.Status` would give two fields that can
disagree — exactly the drift between `Status` and `CommunityMemberId` that slice 8 had to fix. It
is computed from the active occupant rows.

### Reservations and allocation

A reservation is only meaningful if it is honoured, so `PlotOccupantService` was changed too:

- Allocating a reserved plot to anyone but the member it is held for is **refused by name**.
- Allocating it to that member **consumes** the reservation.
- The plot selection dropdown offers Reserved plots as well as Vacant ones, because the service
  decides who may take one — the dropdown does not know the member yet.

*Verified: a past end date, an end date over a year out, a double reservation, reserving an
allocated plot, releasing a plot that is not reserved, allocating to the wrong member, and
allocating to the right one — each refused or accepted with the reason stated.*

### Also

- `PlotBoundaryPointRepository` passes `useSoftDelete: false`, so its `DeleteEntityAsync` actually
  removes the row. Every other repository takes the default, which marks the entity `Modified` and
  changes nothing — the defect behind the no-op deletes in five earlier slices. A boundary is
  replaced wholesale on re-survey, so its superseded beacons have to go; the plot's history records
  that the boundary changed. *Verified: replacing four beacons with three leaves exactly three.*
- Editing a plot without supplying beacons leaves the stored boundary alone. *Verified.*
- `PlotHistory` rows are now written by reserve and release as well as allocation, through a
  shared `BuildHistory` helper so every path records a status change the same way.

### Two things that broke during this phase, and what they were

Both were mine, found by testing rather than by reading:

- **The plot list threw on every request** once `BoundaryPoints` was added to the view model.
  AutoMapper matched it by name to the entity collection and had no `PlotBoundaryPoint` to
  `PlotBoundaryPointViewModel` map. The error surfaced as "An unexpected error occurred while
  retrieving plots", which also swallowed the reservation messages I was trying to read — the
  reservations had in fact succeeded.
- **The edit screen returned 500** because I wrote its JavaScript in an `@section Scripts`. The
  shared layout renders no such section, and Razor throws when one is declared and not rendered.
  Every other view in the project uses an inline `<script>` for that reason.

### Still open in this area

- **`Village.HeadsmenId` cannot hold more than one headman** — the blocker described above.
- **Nothing sets `UnderDispute`**, so requirement 11 is not fully met. It belongs with the dispute
  module, where a status set by nothing would otherwise be a status that lies.
- **Lapsed reservations are not released automatically.** There is no scheduled job, and silently
  freeing a plot someone is waiting on is worse than showing it as lapsed, which the list does.
  The migration carries the query that finds them.
- **The registration form does not yet collect the new fields** — only the edit screen does. The
  service accepts them on both paths and they are verified on both; the Manage modal has not been
  widened, because it is already three forms deep and belongs in the applications phase.

---

## 2026-11-29 — Module 02 specification received

The Traditional Council specification: 50 requirements, assessed line by line in
**[REQUIREMENTS-COUNCIL.md](REQUIREMENTS-COUNCIL.md)**. **8 done, 20 partial, 22 missing.**

More is half-built here than in the Plot module and less is finished. The council record, its
members, its office, its chief and its villages all exist with services, controllers and views.
What is absent is everything that makes the council an administering body rather than a row:
committees, meetings, resolutions, policies, configuration, leadership history, consolidated
views and reporting.

Three findings that reach beyond this module:

- **A council exists twice and the two are not connected.** `Tenant` is the isolation boundary
  and carries the status; `TraditionalCouncil` is the domain record. Nothing says they are the
  same council, and nothing stops one tenant holding two `TraditionalCouncil` rows. Requirements
  46 to 49 are about one, requirements 1 to 17 about the other.
- **The missing level is a village section.** `Ward` exists but hangs off `Municipality` — it is
  municipal, not a village subdivision. That is why a village cannot have more than one headman,
  and it is what requirements 9 and 22 ask for. It also unblocks five Plot requirements.
- **`DeleteTraditionalCouncilAsync` is the sixth no-op soft delete.** Same defect as Village,
  Cemetery, BurialSite, DeathReport and Plot: it calls the repository delete whose only mutation
  is commented out, reports success and changes nothing.

Also recorded: `TraditionalCouncil` and `Family` do not implement `IEntity`, though
`TraditionalCouncil` carries every one of its members; `eLevy` and `ePlotType` are compiled
enums, so a council cannot configure its own fees or plot types without a deployment; `Levy` has
no effective dates, so changing a fee rewrites history; two people can hold the same council
position at once; and PayFast credentials are application-wide, so in a multi-council deployment
every council's money would go to one merchant account.

Three requirements I recommended against building as written — a general approval-workflow
engine, editable document templates, and Excel export pending a library decision — with a
narrower alternative proposed for the first two.

---

## 2026-11-29 — Headman jurisdictions: a village may have several headmen

Verified over HTTP against the persistent local database, and the backfill verified separately
on a throwaway that was dropped afterwards. **Nothing was run against the hosted database.**

Closes Module 02 requirements 9 and 22, and unblocks Module 01's 3, 25, 85, 88 and 91.

### What the council told me, and what it changed

I had this wrong twice. The assessment said `Plot` needed its own `HeadmanId`; then, reading
`Village.HeadsmenId` as a single foreign key, I reversed myself mid-build and decided a village
has exactly one headman. Both were wrong:

1. **A village can have more than one headman**, by size and subdivision.
2. **A plot does not need one of its own.** It falls under a jurisdiction, and the jurisdiction
   is structural.

And then, precisely:

> A headman's jurisdiction can be an entire village, ward or section. Allow a headman to be
> assigned directly to a village; to a specific ward or section within a village; and to oversee
> multiple villages or sections. Do not make a section or ward mandatory. Also distinguish
> traditional wards from municipal electoral wards, as they do not necessarily share the same
> boundaries.

### The model

**`VillageSection`** — a subdivision of a village, with `eVillageSectionType` recording what the
council calls it: Section, Traditional Ward, Zone, Other. **This is not `Ward`.** That one hangs
off `Municipality`, its boundaries are drawn by the municipality, and the two need not agree. The
screen says so in as many words, because the application now has both.

**`HeadmanJurisdiction`** — one area a headman covers:

| `VillageSectionId` | Means |
| --- | --- |
| null | the whole village — the ordinary case for a village governed as one |
| set | that section only, and the village may have other headmen over other sections |

`VillageId` is always set, even for a section, so "which villages does this headman cover" stays
one query. Several rows per headman gives oversight of many villages or sections. Nothing limits
how many headmen cover one area — the specification asked for flexibility there, not a rule.
Unique on `(HeadsmanId, VillageId, VillageSectionId)`; SQL Server treats nulls as equal in a
unique index, so it catches a repeated whole-village assignment as well as a repeated section.

*Verified over HTTP:* whole village assigned; the same again refused by name; a second headman
over a section of the same village accepted; a section of the wrong village refused —
"Section B is not a section of Tshiame"; the first headman also given a second village. The
result is two headmen on one village, which the old model could not express at all.

### `Village.HeadsmenId` is gone

One source of truth. Thirteen readers moved across:

| Where | Was | Now |
| --- | --- | --- |
| `VillageService` | `filter: v => v.HeadsmenId == headsmanId` | villages reached through the headman's jurisdictions |
| `VillageService.AddVillageAsync` | mapped the column | creates a whole-village jurisdiction where the form named a headman, in the same save |
| `VillageViewModel` | `HeadsmenId` + a `Headsman` entity | `HeadmanNames`, a list |
| `HeadsmenViewModel` | `List<Village> Villages` | `Jurisdictions`, named areas |
| `Headsmen/Index` | a bare village count | the areas named, "Section B, Mahlakeng" |
| `PlotProfile` | one name off `Village.Headsmen` | every active jurisdiction, section named |
| `CommunityMemberController`, `ProjectController`, `VillageController`, `VillageInformation` | the single headman | the list |

The migration **backfills before it drops**. Every village that named a headman becomes a
whole-village jurisdiction, carrying the headman's appointment date rather than today's, with the
village's tenant copied across. *Verified on a throwaway database migrated to the step before:
the assignment came through as `WHOLE VILLAGE`, dated 2019-03-01 from the headman's appointment,
tenant matching, and the column then dropped.* A dangling reference is impossible — the column
has a foreign key — so no assignment is lost.

### Three defects fixed in passing

- **`ProjectController` and the employment-confirmation letter both dereferenced
  `village.Headsmen` unguarded** on a nullable foreign key, so a village with no headman threw.
  Found while mapping the readers; both now read the list.
- **`VillageController.VillageInformation` had its null check below the dereference** — it parsed
  `village.Latitude` first, so a village that was not found threw a `NullReferenceException`
  instead of returning the 404 the check was written to return. *Verified: 200 for a real
  village, 404 for a missing one.*
- **The first attempt at the migration failed** on SQL Server's "may cause cycles or multiple
  cascade paths": a village reaches `HeadmanJurisdiction` twice, directly and again through its
  sections. All three of the jurisdiction's relationships are `NoAction` on delete now, which is
  right anyway — a jurisdiction records who was responsible for an area and from when, and
  deleting a village should not erase that.

### The screen

`/Jurisdiction` — one controller over two services. Sections and jurisdictions are separate
concerns in the domain, each with its own service and rules, but to a clerk they are one job:
divide the village, then say who covers each part. The section dropdown follows the village
dropdown, and the server refuses a mismatch regardless.

*Verified:* a section added; a duplicate name in the same village refused; a nameless section
refused; and deactivating a section still covered by a headman refused — "Section B still has 1
headman assigned to it. End those first."

### Still open

- **`Plot` does not record which section it sits in**, so where a village has several headmen the
  plot screens list all of them rather than the one responsible. That is honest — the data to
  narrow it does not exist — but requirement 91, jurisdictional access control, will need it.
- **`Village.Sections` has no screen of its own**; sections are managed from the jurisdiction
  screen, filtered by village.
- Nothing yet uses a jurisdiction for **authorisation**. The structure is in place; the row-level
  check is Module 02 Phase C.

---

## 2026-11-30 — Council identity and standing (Module 02 Phase B)

Verified over HTTP against the persistent local database, `tms_local`. **Nothing was run
against the hosted database.** Closes Module 02 requirements 2, 3, 4, 44, 46 and 47, and
repairs 5.

### What a council now is

| Field | Why |
| --- | --- |
| `ReferenceNumber` | Unique per tenant. Taken from the council where it has one, generated as `TC-0001` otherwise, numbered by establishment date. Fixed once assigned, because it is quoted on correspondence and permits. |
| `AlternativeName` | Councils are commonly known by a second name — an older one, a clan name, or the gazette's spelling against the one in daily use. The list search matches it. |
| `RecognitionReference`, `RecognitionDate` | The proclamation or notice that recognised the council, kept **separate from `EstablishedDate`**: a council usually exists customarily for generations before the state writes it down. |
| `Status`, `StatusChangedOn`, `StatusReason` | `eCouncilStatus`: Active, Suspended, Deactivated. |

`TraditionalCouncil` also implements `IEntity` now. It carried every one of the interface's
members and declared none of them, so nothing written against `IEntity` could see it.

### Status, and the delete that did nothing

`DeleteTraditionalCouncilAsync` called the generic repository's soft delete, whose only
mutation — `entity.IsActive = false` — is commented out. It reported success and changed
nothing at all. Deleting a council was never the right operation anyway: villages, plots,
members, levies and burials all hang off it. It is a status change now, and the reason is
part of the operation rather than a nicety — a council put out of operation without a
recorded reason cannot be answered for later.

*Verified over HTTP:* suspension with no reason refused and **nothing written**; suspension
with a reason recorded with actor, timestamp and reason; suspending an already-suspended
council refused by name; reactivation; deactivation. After deactivation the council's
**2 villages, 3 headman jurisdictions and 2 village sections were all still present**.

`IsActive` is kept in step with `Status` (true only while Active), because it is what the
generic repository and any `IsActive` filter read, and three states will not fit in a flag.

**Still open:** the repository's commented-out soft delete is untouched, so the other five
services that call it still report success and change nothing. Fixing it there needs
`Repository<T>` to know about `IEntity` — it is constrained to `class` — and would change
behaviour for five services at once in an application where no list filters on `IsActive`.
That is its own slice, not a line to slip into this one.

### Three unique indexes where there were none

The service checked the name and the chief in application code and **nothing backed either**,
so two concurrent registrations could each find no duplicate and both insert.

- `IX_TraditionalCouncil_TenantId_Name` — unique
- `IX_TraditionalCouncil_TenantId_ReferenceNumber` — unique
- `IX_TraditionalCouncil_ChiefId` — unique; a chief leads exactly one council

The first two include the shadow `TenantId`, so they are declared after
`ApplyTenantIsolation` has added that column. Two councils in different tenants may share a
name; two in the same tenant may not.

*Verified over HTTP:* a duplicate name refused — "A Traditional Council named 'Bakoena
Traditional Council' already exists"; a duplicate chief refused — "That traditional leader
already leads another Traditional Council"; and a valid registration with the reference left
blank, which came back as `TC-0002` with its alternative name, recognition reference and
**its posted establishment date of 1921-09-14**.

### The bug that made every refusal in the application invisible

This one is the slice's real find, and it is not about councils.

`ValidationResponse("some message")` fills **`ErrorDescription`** and leaves `Message` null.
Eighteen controller actions do `TempData["error"] = response.Message`. The notification
partial only raises an alert when the value is not null. So **every refusal built that way
was silent**: the operation was correctly declined, nothing was written, and the clerk was
told nothing whatsoever — the screen simply came back unchanged.

I found it because my own new refusals were invisible and I spent some time assuming my test
harness was dropping cookies. It was not.

Fixed in one place — `Message` now falls back to `ErrorDescription` — so all eighteen sites
are fixed at once, and a service that does set an explicit message still wins.
*Verified: "A reason is required to suspend a council" now reaches the screen.*

The partial also had no branch for `TempData["warning"]`, so anything set under that key was
discarded. Added.

### Over-posting through the mapper

`CreateMap<TraditionalCouncilViewModel, TraditionalCouncil>().ReverseMap()`, used by the
update path as `_mapper.Map(model, entity)`, made every member of the view model writable
onto the entity: `Status`, `ReferenceNumber`, the audit columns, and the `Chief`,
`Municipality`, `Villages`, `Office` and `CouncilMembers` navigations. The map is one
direction now, the service assigns the identity fields by hand, and the view model's entity
navigations are `[BindNever]`.

Status moves only through `SetStatusAsync`. The reference number cannot be changed at all.
The chief is not on the edit path: changing who leads a council is a succession, not a
detail edit.

### Defects fixed in passing

- **The establishment date was being thrown away.** The form posted `EstablishedDate` and
  `AddTraditionalCouncilAsync` set `DateTime.UtcNow` regardless, so every council was
  recorded as established on the day it was captured. The one council in the local database
  was dated 2026-11-29.
- **A council could not be corrected after registration.** `UpdateTraditionalCouncilAsync`
  has existed since the beginning with **nothing calling it** — no controller action, no
  screen. Added both.
- **Every failure path in `RegisterTraditionalCouncil` returned `View(model)`**, and there is
  no `RegisterTraditionalCouncil` view — the form is a modal on `Configurations/InitialSetup`.
  So each of them returned a 500 in place of the validation message it was trying to show.
  They redirect back to the form now, carrying the message.
- **A failed logo upload threw and took the registration down with it.** A logo is
  presentation, not identity. The council is registered and the clerk is told the logo did
  not save — and told it *after* the save succeeds, not before, so the message cannot claim
  a council was registered that the service then refused.
- **The edit path overwrote `MunicipalityId` unconditionally.** A post that omitted the field
  set the column to `Guid.Empty` and died on the foreign key; a crafted one could point the
  council at another council's municipality. It is only moved when a municipality is named,
  and only to one that exists. *Found by my own test posting without it.*
- **`Region` was never collected.** The registration form had no field for it although the
  list screen displays it, so it was null for every council registered through that form.
- **`DbUpdateException` was reported as a duplicate whichever error it was.** A foreign key
  violation arrives the same way, and calling it a duplicate sends the clerk looking for a
  council that does not exist. Checked now — and read from the message rather than
  `SqlException.Number`, because this is the application layer and it has no reference to the
  SQL Server provider.
- **A duplicate `Update` on the council repository.** It did exactly what the generic
  `UpdateEntityAsync<T>` does, with its own save call. Its one caller moved across.

### The design-time factory was quietly migrating a different database

`ApplicationDbContextFactory` falls back to a LocalDB database called `TradCouncilDb` when
`ConnectionStrings__DefaultConnection` is not set — it deliberately does not read user
secrets, so that `dotnet ef` can never touch production by accident. That is right, but it
is **silent**: `dotnet ef database update` with no environment variable set reports ten
migrations applied and "Done", against a database the application never runs. It did exactly
that to me here, and I only noticed because the columns were missing afterwards.

It now says which database it is using, on stderr, every time. The supplied case prints the
server and catalog parsed out of the string, never the string itself, so a password cannot
reach a console or a build log.

### The structural finding, answered rather than built

The assessment recorded that a council exists twice — as `Tenant` and as
`TraditionalCouncil`, unconnected. Having worked through it: they are **not the same thing**,
and connecting them with a foreign key would be wrong.

A tenant is the subscription that licences the software and owns the rows. A council is the
customary body recognised by the province, with a chief, a jurisdiction and an establishment
history. The link already exists — the shadow `TenantId` that tenant isolation stamps on
every row of the council table — and it is deliberately *not* a property on the entity, so
application code cannot set it. Giving `TraditionalCouncil` a real `TenantId` would collide
with that shadow column, which is exactly why `UserAccount` had to be exempted from tenant
isolation.

The two statuses are likewise separate on purpose, and `eCouncilStatus` says so in its
remarks: a council can be suspended by the province while its subscription is current, and a
subscription can lapse while the council is perfectly lawful. Neither implies the other.

### The migration

`CouncilIdentityAndStatus`. Three things could fail on data already in the table, so each is
checked first and reported in words:

- the text columns are being given lengths, and a longer value would be truncated;
- `Name` becomes unique per tenant, and two councils might share one;
- `ChiefId` becomes unique, and the "one council per chief" rule has never been indexed.

The reference number is **backfilled before its unique index is created** — every existing
row holds the empty default and the index would fail on the second one. `ROW_NUMBER()` over
establishment date with the primary key breaking ties, so the numbering is deterministic
rather than whatever order the engine reads in. `Status` is backfilled from `IsActive`:
inactive becomes Deactivated, with no reason invented and the timestamp left null.

*Verified on `tms_local`:* the existing council came through as `TC-0001`, Active, its records
intact, and all three unique indexes present.

### Still open

- The repository's commented-out soft delete, in the five other services (above).
- `Family` does not implement `IEntity`.
- No change history: `ModifiedBy`/`ModifiedOn` hold the last change only. Requirement 45.
- Requirement 6's duplication stands — `District` is a free string beside
  `Municipality.DistrictName`, two places holding one fact.
- The council logo still uploads into `wwwroot`. Phase C.

---

## 2026-11-30 — Village, end to end

Verified over HTTP against the persistent local database and covered by 33 new tests.
**Nothing was run against the hosted database.**

### Registering a village was impossible

The headline. `CreateVillage.cshtml` offered a **"Select Traditional Leader"** dropdown bound
to `ChiefId` — a property the village has no column for — and **never collected
`TraditionalCouncilId` at all**. So every submission arrived with `Guid.Empty` for the
village's parent and the insert was refused:

```
The INSERT statement conflicted with the FOREIGN KEY constraint
"FK_Villages_TraditionalCouncil_TraditionalCouncilId"
```

The clerk saw "An unexpected error occurred while creating the village." *I reproduced this
over HTTP before changing anything, and again afterwards to confirm it now succeeds.*

The form asks for the council now. It also asks for a headman, which the service has always
been able to turn into a whole-village jurisdiction in the same save, and for an optional
code. **Province and Municipality are gone from it**: both were collected and discarded —
`Village` has no column for either — and they are not being added, because the village's
council already records both. Two places holding one fact is how they come to disagree. The
read model fills `Province` from the council, so every listing showed the enum's default
before this.

### A village could never be edited

`UpdateVillageViewModel` held two members: `Name`, and a `CheifId` whose spelling matched
nothing on the entity and was silently dropped by the mapper. The service maps that model
onto the village, so **the name was the only thing about a village that could be corrected** —
not its description, region, founding date, language, culture, tribe, population, land area,
motto or position.

In practice not even the name, because **nothing called the update action**. And both its
exits were broken: `View(model)` on failure asks for an `UpdateVillage` view that does not
exist (a 500), and success redirected to `Index`, an action this controller does not have
(a 404).

The model carries the real editable fields now, the service assigns them one by one rather
than mapping a posted model onto the entity, and the village profile has an Edit screen that
calls it. *Verified: every field round-tripped through the form.*

### Deactivation had no way in and no way out

`DeleteVillageAsync` had no caller — nothing could take a village out of use. And
`GetAllVillagesAsync` filters on `IsActive`, so had anything deactivated one, it would have
vanished from the list, the pickers and the screens with **nothing in the application able to
bring it back**.

- Deactivate is on the village profile.
- `ReactivateVillageAsync` is new, with **Show inactive** on the list screen to reach it.
- Reactivation is refused if another village has taken the name meanwhile, since the name is
  now unique — with a message saying so rather than a duplicate-key error.
- "Already inactive" returned `new ValidationResponse { Message = ... }`, which leaves
  `IsError` false, so the caller treated it as success. It is a refusal now.

*Verified over HTTP:* deactivate; deactivate again refused by name; hidden from the default
list; visible under Show inactive; reactivated; records underneath retained.

### A unique index behind the duplicate check

The service refused a duplicate name on create and **nothing in the database enforced it**,
so two concurrent registrations could each find no duplicate and both insert. Update did not
check at all, so a village could simply be renamed onto another one.

`IX_Villages_TenantId_Name`, unique, scoped to the tenant — two councils may each have a
Tshiame, one council may not have two. The migration refuses to run if duplicates or unnamed
villages already exist, and says which.

### The village profile called the internet on every view

`GetPlaceName` did a reverse-geocoding lookup against `nominatim.openstreetmap.org` **every
time anyone opened a village**, with `.Result` twice — a synchronous block on an async call,
which is a thread-starvation and deadlock risk — over a `new HttpClient()` per request, with
no timeout and no caching. A slow third party hung the page.

The mechanics are the lesser problem. It **sent the council's village coordinates to an
outside service on every page view**, which is not something a page view should do quietly.
The coordinates and the Google Maps link were already on the page, so removing it costs
nothing. *Verified: no outbound request during a profile view.*

The same action also asked the database for the chief's name **twice** — once for a ViewBag
and once for the model — a value the service already resolves from the council it eagerly
loads. Both calls dereferenced `village.TraditionalCouncil.ChiefId` with no null check, so a
village whose council is missing, or filtered out by tenant isolation, threw rather than
rendering.

### Cancellation tokens

Asked for during the slice, and right: only `GetVillagesForSelectAsync` took one. Every
method on `IVillageService` takes a `CancellationToken` now and passes it to the repository,
and the controller actions take the request's token so an abandoned request stops work
instead of finishing into nothing.

Two repository members had no token to pass — `DoesEntityExistAsync` and the unit of work's
`SaveChangesAsync`. Both now accept one with a default, so every existing call site compiles
unchanged.

### Smaller things fixed

- The list action copied `VillageViewModel` into a second `VillageViewModel` field by field,
  **dropping `HeadmanNames`, `Moto`, `Latitude` and `Longitude`** — so the list could never
  show which headmen cover a village.
- `CreateVillageViewModel.Population` was a `double` against an `int` column; AutoMapper
  truncated it quietly.
- `CreateVillageViewModel` carried a `TraditionalCouncil` entity navigation with a bare
  mapper profile — a posted form could write into the council through the village. Gone, and
  the read models' entity navigations are `[BindNever]`.
- No field lengths or ranges on either village model. Added, matching the columns.
- The logo was `required` on the form while the service treated it as optional.
- `_unitOfWork` was a **public** field on the controller.
- A failed create redisplayed the form **without rebuilding the dropdowns**, so the clerk
  could not resubmit.
- The create path never recorded who registered the village: the audit columns kept their
  `"System"` defaults.
- Coordinates were unvalidated — a latitude of 2000 stored, drawn on the map screens and put
  into a Google Maps link. `GeoValidation` is shared with `PlotService`, which had the same
  check written inline.

### Found outside this slice

**A database outage is reported to the user as "invalid credentials."** `SignInAsync` wraps
its whole body in `catch (Exception)` and returns `null`, which the controller renders as a
failed sign-in. LocalDB went down mid-slice and the application told me my password was
wrong; the stack trace in the log showed SQL Server connection retries. Not fixed here — it
belongs to the authentication slice — but it cost me twenty minutes and it will cost a user
more.

### Tests

33 new tests over registration and lifecycle, 66 in the suite, all passing against LocalDB.
Checked that they bite: removing the council check fails 1, making deactivation a no-op
fails 5.

The harness is shared between the council and village slices now, and its `Dispose` is
idempotent — a test that disposed explicitly as well as through `using` failed in teardown
rather than on what it was testing.

### Still open

- `VillageRepository.Update` duplicates the generic `UpdateEntityAsync`, with its own
  `SaveChanges` outside any surrounding transaction. The council's equivalent was removed;
  this one still has callers elsewhere.
- The council registration modal embedded in the village profile posts no `ChiefId` and no
  `MunicipalityId`, so it is refused by the council service's validation. It needs the same
  treatment the main council form got.
- `VillageStats` returns a view with no model.
- Deactivating a village says nothing about the families, plots and members under it. It
  does not check for them or warn.

---

## 2026-12-02 — Municipality and Ward, end to end

Verified over HTTP against the persistent local database and covered by 28 new tests
(94 in the suite). **Nothing was run against the hosted database.**

### Adding a ward was a GET

The form carried no `method`, so it submitted by GET, and the action had neither
`[HttpPost]` nor `[ValidateAntiForgeryToken]`. The consequences:

- a ward's details travelled in the query string, into browser history and the server log;
- **any page on the internet could create a ward in this installation** by pointing an image
  or a link at the URL — no token, no POST, nothing to stop it.

*Verified: the same GET now returns 405 and creates nothing.* The form posts, the action
requires a token, and both the null-model and service-error paths redirect with a message
instead of throwing or returning a view that does not exist.

### `UpdateWardAsync` could not work

Four things wrong in nine lines:

```csharp
var existingWard = await _context.Ward.GetAllAsync<Ward>(w => w.Id == wardViewModel.Id);
Guard.AgainstNull(existingWard, nameof(existingWard));
_mapper.Map(wardViewModel, existingWard);
await _context.ServiceProvider.UpdateEntityAsync(existingWard);
```

`GetAllAsync` returns a **collection**, not a ward. The guard tests that collection for null,
which an empty one is not, so **a ward that does not exist passes straight through**. The
mapper is asked to map a `WardViewModel` onto an `ICollection<Ward>`, which it has no map
for. And the save goes through **`_context.ServiceProvider`** — the service provider
repository, not the ward one. Every call landed in the catch and returned "An error occurred
while updating the ward". Rewritten; now covered by tests.

### A ward's number did not have to be unique

The duplicate check was on `Description`, so one municipality could hold two wards numbered
5 while being refused two called "Ward 5". The number is what identifies a ward. It is
checked on the number now and backed by `IX_Ward_MunicipalityId_Number`, unique.

### A posted form could create a municipality through a ward

`AddWardAsync` assigned `Municipality = wardViewModel.Municipality` straight from the view
model, and the profile is a bare `ReverseMap`. Municipalities are **shared by every council
in the system** — they are deliberately exempt from tenant isolation — so this was a path
from one council's form into data every other council depends on. The navigation is gone from
the insert; the foreign key is the whole relationship. *Covered by a test that posts a
municipality entity through a ward and asserts none is created.*

### The municipal code was never collected

`Municipality.Code` is the national code — FS194, NW383. The registration form had no field
for it, so **every municipality was stored with an empty code**, and the pickers that label
them `"({Code}) {Name} Municipality"` read `"() Name Municipality"`.

The form asks for it, the service requires it and upper-cases it, and it is unique.
*Verified over HTTP: a blank code refused; "fs191" stored as "FS191".*

### Counting wards instead of storing a number

`NumberOfWards` was a column, set by a number typed on the registration form, beside the ward
rows themselves — two places holding one fact, which disagree the moment a ward is added or
retired. It is now computed from the ward rows and the form field is gone.

### Reads that returned nothing, or threw

- **`GetAllMunicipalities`** projected `Address`, `ContactDetails`, `Wards` and `Councillors`
  with **no includes**, so all four were null or empty for every municipality in the list.
- **`GetMunicipalityByIdAsync`** threw a bare `Exception("Error: municipality not found")` —
  a 500 where a not-found was meant — and also included nothing.
- **`GetWardByIdAsync`** guarded with `Guard`, which throws, so a missing ward was a 500.
- **`GetWardsByMunicipality`** threw `ArgumentNullException` on an empty id, and
  **`GetMunicipalityByVillage`** guarded the same way. Both feed dropdowns that call them
  whenever the select above them changes, **including when it is cleared** — so clearing a
  select produced a 500. *Verified: both now return empty and 200.*
- The list and the by-id lookup had separate hand-written projections that disagreed; one
  `ToViewModel` now serves both.

### The JSON endpoint threw its own answer away

`GetWardByMunicipality` projected `{ id, name }` into a local and then returned the whole
view model instead. The dropdowns only worked because that model happens to carry a
`Description`. Returning the view model also serialised its `Municipality` entity to the
browser.

Before changing it I checked all three consumers — the setup screen, `Plot/Manage` and
`CulturalEvent/Manage` — and every one reads `id` and `description`. **That is the contract**,
so the new explicit shape keeps both names and adds `number`. *Verified over HTTP.*

### A regression I introduced, and how it was caught

Dropping the `Municipality` entity from the ward view model broke the setup screen: its ward
dropdown did `w.Municipality.Name`, unguarded, and the page 500'd. The HTTP pass caught it
immediately. Fixed in all three places that walk into the entity, two of which now read
`MunicipalityName`; the third, on the council, is guarded.

Worth noting: the `CommunityMemberController` copy already had a null guard, so it would not
have thrown — it would have **silently dropped the municipality from every ward label**,
which is the harder failure to notice.

### Smaller things fixed

- **The third hand-rolled logo uploader.** No size check, any extension accepted, part of the
  caller's own filename kept in a path served to browsers, and the Logos folder assumed to
  exist. Replaced with the shared `ImageUpload.SaveAsync`, as the village controller was.
  A failed upload used to `throw` and 500 the registration; the municipality is saved and the
  clerk is told.
- **`catch (Exception ex) { throw new Exception(ex.Message); }`** in both services — type and
  stack discarded, and the exception escaped the service so the controller's error handling
  never ran.
- **No field lengths at all** on either entity: every string was `nvarchar(max)`.
- **`IsActive` had no default**, unlike every other entity, so a row created without the
  service setting it explicitly was born inactive. Same for the other audit columns.
- **No `IsActive` filtering** anywhere: inactive municipalities and wards were offered in
  every picker. There was no way to retire a ward at all; there is now.
- **Audit columns hardcoded `"System"`** in both services, so nothing recorded who added a
  municipality or a ward.
- **`MunicipalityService` injected `ITraditionalCouncilService` and `IVillageService` and
  used neither** — two service graphs built for every request that touched a municipality,
  and a standing invitation to a circular dependency.
- Cancellation tokens throughout; the two methods that accepted one were not passing it on.

### The governance finding

`Municipality` and `Ward` are deliberately exempt from tenant isolation, and the reasoning
holds: several councils sit inside one municipality and none of this is private. But the
consequence is now written on the entity, because it is not obvious: **a user of any council
can change, or deactivate, a municipality that every other council depends on**, and nothing
in the application constrains that. Row-level authorisation over shared geography is still
open — it is the same gap as Module 02 requirement 43.

### Still open

- `Municipality` has no update and no deactivate path. The service can only add and read.
- Nothing warns before deactivating a ward that plots or events still reference it.
- `eMunicipality`, an enum of municipality names, still exists beside the `Municipality`
  entity. The village form used it until the previous slice; nothing uses it now.
- `Councillor` is in this module and has had no pass.

---

## 2026-12-02 — Configurations/InitialSetup

A pass over the one screen that configures a fresh installation. Eight forms live on it.
Verified over HTTP; 94 tests still pass. **Nothing was run against the hosted database.**

### Three of the eight forms submitted by GET

None of them carried `method="post"`. What each one did:

| Form | Action | What happened |
| --- | --- | --- |
| Add Village | `CreateVillage` | GET matched the **`[HttpGet]` overload**, which re-rendered the create page. Everything typed, logo included, was **silently discarded**. The modal has never created a village. |
| Add Headsmen | `AddHeadsmen` | Action is `[HttpPost]`, so the submission was a **405**. The modal has never added a headman. |
| Add Councillor | `AddCouncillor` | The action carried **no verb attribute at all**, so it accepted GET - **a councillor was created by a GET request**, with no antiforgery token. The same hole the ward form had. |

The village one is the nastiest of the three, because it looks like it works: the page comes
back, no error, and nothing has been saved.

*Verified: all eight forms now carry `method="post"` and render a token; `AddCouncillor` and
`AddHeadsmen` return 405 to a GET and create nothing; and both modals were then driven through
by POST - the councillor was added, and the headman reached the service and came back with its
real validation messages.*

`AddCouncillor` also threw `ArgumentNullException` on a null model and returned `View(model)`
on a service error, for which there is no Councillor view — a 500 in place of the message.

### The catch block was itself a 500

```csharp
catch (Exception ex)
{
    _logger.LogError(ex, "Failed to load Initial Setup configuration view.");
    return View("Error", new { message = "..." });
}
```

`Error.cshtml` declares `@model ErrorViewModel`. Handing it an anonymous object throws
`InvalidOperationException` while rendering, so **the one place meant to turn a failure into
a readable page produced an unhandled 500 of its own** and the message never reached the
screen. It passes an `ErrorViewModel` with the request id now, and puts the message in
`TempData` where the notification partial can show it.

### Smaller things

- `_unitOfWork` was a **public** field on the controller, the third one found this way.
- `_logger` was not `readonly`.
- No `[HttpGet]` on the action, and no cancellation token; both added, and the token is
  passed to the three services that now accept one.
- The chief dropdown offered **inactive chiefs**; filtered.

### Deliberately not changed

The action loads five full collections to build five dropdowns — councils with their
villages, municipalities with their address, contact, wards and councillors. Projections
already exist for three of them (`GetMunicipalitiesForSelectAsync`,
`GetWardsForSelectAsync`, `GetTraditionalCouncilsForSelectAsync`) and would be much cheaper,
but each renders a **different label** from the one this screen shows, so switching would
change what the clerk sees. Worth doing with the labels agreed first, rather than silently.

The reads run one after another, which is correct, not slow: they share one `DbContext`, and
it is not thread-safe, so `Task.WhenAll` here would throw rather than help.

### A correction

I first reported that the councillor form fails to collect `MunicipalityId`, by analogy with
the village form. **That was wrong** — my field extraction stopped short of the end of the
form. It collects all twelve of the view model's members. It does post `TermStartDate` and
`TermEndDate`, which the view model has no properties for, so those two are discarded; that
belongs to the Councillor slice.

### Note on the local database

LocalDB became unreachable from the automation shell twice during this work while a
`sqlservr` process was running — instances are per-session, and the interactive desktop
session owns it once Visual Studio has started it. The application reported this as
**"Sign-in failed (invalid credentials)"** both times, which is the `SignInAsync`
catch-everything recorded in the village slice. Still not fixed; still misleading.

---

## 2026-12-02 — Councillor, Module 04 Phase A

The councillor record itself. Verified over HTTP against the persistent local database and
covered by 29 new tests (123 in the suite). **Nothing was run against the hosted database.**

Closes requirements 1, 3, 4, 20, 22 and 51; moves 49, 50 and 57 forward.

### A councillor could not be seen once registered

`GetAllCouncillorsAsync` was `throw new NotImplementedException()`. There was no councillor
screen of any kind, no search, no profile, and no way to correct a mistake — registration
went through a modal on the setup page and the record then vanished from view. Requirements
49, 50, 51 and 52 all rested on that one method.

There is now a councillor list screen — the first in the application — with search over name,
surname, ID number and party, and filters for municipality, type and appointment status.
**The search and the filters run in the database**, composed into the query, and round-trip
through the query string so a filtered list can be bookmarked. The earlier list screens
filter client-side, which stops working as soon as there are more rows than fit on a page.

*Verified over HTTP:* each filter in turn, matching and non-matching, plus a search term that
matches nothing.

### A councillor could not be corrected

There was no update method — and the view model carried **no identifier**, so there was
nothing an update could have been addressed to. Both added, with an edit form per row on the
new screen. *Verified: every editable field round-tripped through the form.*

The appointment status is deliberately **not** editable there. Resigning, suspending or
retiring a councillor is a recorded event with a reason and a date, not a dropdown on a
details form; that is Phase C. A test asserts an edit cannot move it.

### Held to the same identity rules as everyone else

A councillor escaped the South African ID check entirely while chiefs, headmen and
beneficiaries did not. `PersonValidation` — which already does names, lengths and the ID
structural check, with a passport escape for foreign nationals — now covers councillors too.

**This has a real consequence worth stating.** The one councillor already in the local
database was captured before any validation existed and its ID number is **not** structurally
valid, so editing that record is refused until the number is corrected or marked as a
passport. *Verified both ways out: flagged as a passport, accepted; corrected to a valid ID,
accepted.* Any installation with councillors captured earlier will meet the same thing.

### The duplicate rule, and why the index is filtered

The service checked `IdNumber` through **`_context.Ward`** — the ward repository, for a
councillor. It compiled because the generic member takes the entity type, which is how the
mistake survived. Nothing in the database backed the check either, so two concurrent
registrations could each find no duplicate and both insert.

`IX_Councillor_TenantId_IdNumber_Active`, unique, **filtered on `IsActive = 1`**. Filtered
deliberately: requirement 20 forbids duplicate *active* records, not a second term. A plain
unique index would have made it impossible to register a returning councillor for a later
term — so the filter is the requirement, not an optimisation. A test covers exactly that:
close the first record, and the same person can be registered again.

### Smaller things fixed

- **No field lengths at all** on `LastName`, `PartyAffiliation`, `ContactNumber` or `Email` —
  every one `nvarchar(max)`. The email and phone number are format-checked now too.
- **`Municipality` was assigned from the posted view model**, with a bare mapper profile
  behind it — the same path into shared geography that `WardService` had. A test posts a
  municipality entity through a councillor and asserts none is created.
- **Audit columns hardcoded `"System"`**; they record the signed-in user now.
- **`IsActive`, `CreatedBy` and the rest had no defaults**, so a councillor created without
  the service setting them was born inactive — which would also have escaped the filtered
  duplicate index.
- **`GetCouncillorByIdAsync` threw twice**: `ArgumentNullException` for an empty id and a bare
  `Exception("Error: councillor not found")` for a missing record. Both were 500s. It returns
  null, and includes the municipality so the name comes back with it.
- **`throw new Exception(ex.Message)`** discarded the type and stack and escaped the service.
- **Independent status** is the absence of a party rather than a party called "Independent",
  so filtering can tell them apart; the screen renders a blank affiliation as "Independent".
- **Term dates were never checked against each other** — a term could end before it began.
- Cancellation tokens throughout.

### Tests

29 new, 123 in the suite, all passing. Checked that they bite: neutering the duplicate check
fails one.

Two of my own test bugs are worth recording because they are the kind that hide real
failures. The first attached a second instance of an already-tracked entity, which failed in
teardown rather than on what was under test — the harness now has a helper that clears the
change tracker first. The second used a second ID number I had assumed was structurally
valid; the filter test then returned nothing and **looked like a filter bug**. The fix was to
assert the setup, so a bad test fixture reports itself as one.

### Still open in this module

- **Requirement 19 still needs your decision** — a ward councillor representing communities
  under different traditional councils, against a tenant-scoped `Councillor`. Phase B should
  not start until that is settled, because it determines whether the ward relationship is
  per-council or shared.
- `ForcedWardFK` is untouched: still a non-nullable Guid with no foreign key and no
  navigation. That is Phase B, and it is why requirements 49 and 50 are only partial — a ward
  cannot be searched or filtered on while it is not a relationship.
- No status changes, no history, no addresses, no photograph, no community member link.

---

## 2026-12-03 — Councillor Phase B: shared councillors and a real ward relationship

Verified over HTTP against the persistent local database and covered by 22 new tests
(145 in the suite). **Nothing was run against the hosted database.**

Closes requirements 9, 10, 19 and 21; moves 23 forward.

### The structural decision, and what it means

The council settled requirement 19: a councillor is **shared**, not duplicated per tenant.

> A municipal ward councillor can represent communities falling under different Traditional
> Councils. Creating a separate councillor record per tenant would introduce unnecessary
> duplication and potential data inconsistencies.

The model asked for was `Councillor` and `MunicipalWard` shared, a `CouncillorWard`
relationship with effective dates, and a `TraditionalCouncilMunicipalWard` relationship — with
each tenant seeing only councillors associated with its relevant municipal wards.

**`MunicipalWard` already existed**: `Ward` hangs off `Municipality` and has been exempt from
tenant isolation since the tenancy work, described there as "public government geography,
shared across councils". So no second entity was added — the existing one already was it.

What was built:

| | Scope | Why |
| --- | --- | --- |
| `Councillor` | **Shared** — added to the tenant exemption list | A public officeholder, like the geography they are elected to |
| `CouncillorWard` | **Shared** | Joins a shared councillor to a shared ward; it cannot belong to one council |
| `TraditionalCouncilMunicipalWard` | **Tenant-scoped** | Which wards matter to a council is that council's own business, and two councils may legitimately claim the same one |

### Sharing is not the same as showing everyone

That distinction is the whole of the design. `Councillor` is now exempt from the global query
filter, so **nothing in the database narrows it** — a council would otherwise see every
councillor in the country. The scoping is done in `CouncillorService`, and it has to be there
rather than in a query filter, because it depends on the wards a council has *declared*
rather than on a column.

A councillor is in scope when either:

- they hold, or held, one of the municipal wards the council declared; or
- they are a **PR councillor** in a municipality where the council has at least one declared
  ward. A PR councillor holds no ward by definition, so a ward-only rule would have hidden
  every one of them from everyone.

**A council that has declared no wards sees no councillors.** Deliberate: the alternative —
showing everything until the wards are filled in — is the same failure mode that left 40-odd
entities readable across every council before tenant isolation. The councillor screen says so
in as many words when the list is empty, because otherwise the reason is invisible.

*Verified over HTTP:* with no wards declared, the list was empty and explained itself;
declaring a ward made the councillor appear; **declaring the same ward for a second council
left exactly one councillor row in the table** — which is the duplication the council was
asking to avoid.

### `ForcedWardFK` is gone

A non-nullable `Guid` with no foreign key and no navigation. It could hold a ward in another
municipality, or a value that was not a ward at all, and being non-nullable it forced every
PR councillor to carry one — in practice `Guid.Empty`, which is what the single existing row
held.

`CouncillorWard` replaces it with a relationship that records **when an assignment began and
ended**. A ward change ends the previous assignment rather than overwriting it, so the
councillor who held a ward last term stays on record — the core of requirement 23, and what
requirement 30 will need.

The migration backfills any value pointing at a real ward into an assignment **before**
dropping the column, joined against `Ward` so that the empty and dangling values filter
themselves out rather than being guessed at.

### Two filtered indexes, and why each filter earns its place

`IX_CouncillorWard_WardId_CurrentSubstantive` — requirement 21, at most one current
substantive councillor per ward. Filtered three ways:

- `EndedOn IS NULL` — a past assignment must not block the next one;
- `IsSubstantive = 1` — an **acting** councillor serves alongside a vacancy or a suspended
  officeholder, so they must not collide with the person they stand in for;
- `IsActive = 1` — a withdrawn assignment does not hold the ward.

`IX_Councillor_IdNumber_Active` — the Phase A index, **no longer scoped to a tenant**. Now
that councillors are shared, the same person must not be registered twice at all, which is
the point of sharing them. The migration refuses to run if two councils have already
registered the same ID number, because merging those records is a judgement only a person can
make.

### The ward rule

- A ward councillor **must** name a ward, and it must exist and be in their own municipality.
- A PR councillor **must not** — naming one is refused rather than quietly ignored.

*Verified over HTTP, all four:* ward councillor with no ward refused; PR councillor with a
ward refused; ward councillor on a free ward accepted; a second substantive councillor on the
same ward refused by name.

### A screen for declaring wards

Without one the councillor list would simply be empty with no way out, so the declaration
panel sits at the top of the councillor screen — where its absence is felt. `CouncilWards`
is a small separate service rather than more weight on the traditional council service: it is
one relationship with one job.

### Tests

22 new, 145 in the suite. The Phase A tests broke as soon as the ward rule landed, which was
the rule working; their fixtures now declare wards and give ward councillors a ward.

**A mutation test that first appeared to pass.** Disabling the visibility scoping left the
suite green — which would have meant the rule was untested. It turned out my `perl -0pi`
substitution had not matched and had mangled the file instead of changing the condition.
Re-applied precisely with an editor, two visibility tests failed as they should. Worth
recording because a mutation that silently fails to apply reads exactly like a suite with no
teeth, and the difference matters.

Two fixture bugs of my own, both the kind that hide real failures: a second council created
without its own chief (`TraditionalCouncil.ChiefId` is a real foreign key and uniquely
indexed), and tests putting two ward councillors on one ward, which the new rule correctly
refused — the fixtures were wrong, not the rule.

### Still open

- **Closing a councillor record does not end their ward assignment**, so a former councillor
  still holds the ward and it cannot be reassigned. Freeing it belongs with the status
  changes in Phase C, and there is a test that documents the current behaviour rather than
  asserting it is right.
- Phase B has two items left, both small and independent: the **election date** is still not
  separate from the term start (12), and **Term Expired** is still absent from the status
  list (29) — it is the one status derivable from `TermEndDate` rather than set by hand.
- Dropping `TenantId` from `Councillor` discards which council first captured each record.
  That is the intended effect of sharing them, and `CreatedBy` still records who entered it.

---

## 2026-12-03 — Councillor Phase C, and Phase B's two leftovers

Verified over HTTP against the persistent local database and covered by 22 new tests
(167 in the suite). **Nothing was run against the hosted database.**

Closes requirements 12, 23, 24, 25, 26, 27, 28, 29, 30, 31 and 55. The module moves from
14 done to **25 of 57**.

### Phase B's leftovers

**Requirement 12** — `ElectionDate`, separate from `TermStartDate`. A councillor elected in
November commonly takes office in December, and only the second was recorded.

**Requirement 29** — `TermExpired` added to `eAppointmentStatus`, appended at the end because
the values are persisted as integers and inserting one anywhere else silently renumbers every
stored status. It is **derived** rather than set: a term with an end date in the past has run
out whether or not anyone said so. Only `Active` is overridden — a councillor already
recorded as resigned or deceased keeps that standing, which is the more specific fact, and a
test holds that line.

### Status changes

`SetStatusAsync` records the move with a reason, an effective date and the actor, and appends
a `CouncillorChange` row. A reason is **required** for anything that ends office: a removal
with nothing on record cannot be answered for afterwards.

Suspension deliberately does not require one and does not end the ward assignment — **a
suspended councillor still holds the office**, which is exactly why an acting councillor can
serve alongside them. That is also why the one-substantive-councillor-per-ward index is
filtered on `IsSubstantive`.

### Vacancies, and the gap left at the end of Phase B

Phase B ended with a councillor keeping their ward after leaving office, so nobody could be
appointed to it. Leaving office now ends the current assignments in the same operation.

That is also requirement 27: **a vacancy is the absence of a current substantive councillor**,
not a thing to be recorded on a councillor. The declared-ward list already counted current
holders, so a vacancy shows as zero without anything new.

*Verified over HTTP:* a resignation with no reason refused; a suspension accepted and the
ward retained; a resignation with a reason and a back-dated effective date ending the
assignment on that date; and the freed ward then filled by someone else.

### History

`CouncillorChange` holds changes of standing and of party. Ward changes are **not** duplicated
there — `CouncillorWard` already records them with effective dates, and two accounts of one
fact disagree sooner or later. `GetHistoryAsync` reads both and merges them into one
chronology, which is what requirement 31 asks for.

The screen loads a councillor's history on demand rather than rendering every row's history
into the page: a history is unbounded, and that would grow without limit. It is built with
`textContent` throughout, because the reasons are free text typed by clerks.

Nothing updates or deletes a change row. Requirement 55 is now deliberate rather than
accidentally true because no delete had been written.

### A bug the tests found, and one they did not

**Found by a test**: an edit that changed only the party recorded nothing. The party change
was being written by `CreateEntityAsync`, which does not save, and the only save in that path
sat inside the ward-change helper — which returns early when the ward has not changed. The
update now ends with a single `SaveChangesAsync` covering the councillor, the party change and
the ward change together.

**Not found by a test**: the same change then appeared to fail over HTTP after the tests were
green. It was a stale binary — I had started the application with `--no-build` after only
`dotnet test` had rebuilt, so `ForekBase.Web/bin` still held the previous Application
assembly. Rebuilding and retrying showed the change recorded correctly. Worth writing down:
`dotnet test` builds the test project's references, not the web project's output, so
`--no-build` after it can run yesterday's code against today's database.

### Still open in this module

Everything that remains is one of the three things flagged at assessment as not belonging to
this module — the meeting register (33, 34), the service-delivery case tracker (35–43, 54)
and row-level authorisation (47) — plus access control (44, 45, 48), documents and identity
(2, 5, 6, 14), the ward-to-village map (15, 16, 18), and reporting (52, 53).

Of those, **47 is shared with Module 01's requirement 91 and Module 02's requirement 43**:
one piece of work serves all three, and it gets more expensive the longer it waits.

## 2026-12-05 — Chief Phases A and B, built together (Module 05)

Module 05 was assessed at 9 done, 30 partial, 57 missing of 96 requirements, with the honest
note that about 35 of them belong to other modules. This slice took the two phases that are
genuinely Chief — the leader's own record, and then standing, succession and history — and
built them as one, because the second needs the first and the pattern was already settled by
Councillor Phase C. The register now reads 24 done, 26 partial, 46 missing.

### The chief's record could not be corrected

`UpdateChiefAsync` existed, validated through `PersonValidation` and recorded the signed-in
actor. It also had **no caller anywhere in the application**, and there was no edit form. So a
misspelt name, a wrong ID number or a missing proclamation reference was permanent from the
moment of registration. `DeleteChiefAsync` has no caller either; `SetStatusAsync` now covers
what it was for, and better, because it records why.

Four columns were in the same state from the other direction: `ContactNumber`, `Email`,
`RecognitionReference` and `RecognisedBy` had been added to the entity and the view model
earlier in this slice, and nothing wrote them. A column that can never hold anything is worse
than an absent one — it reads as a feature in the schema and in every code review that looks
only at the entity. They are now written on both the create and the edit path, and collected
on both forms. `ClanName`, `Lineage`, `IsGovernmentRecognized` and `RecognitionDate` were on
the view model and on no form at all, so every chief in the database has them null.

### The edit form could retire a leader silently

`UpdateChiefAsync` assigned `AppointmentStatus` straight from the posted view model. That
meant the ordinary correction screen could record a leader as retired, dismissed or deceased
with no reason, no effective date and nothing in the history — and because it did not touch
`IsActive`, the retired leader went on appearing in the register as though serving, while
still holding their ID number against a replacement.

Standing is no longer a field on the edit form. It is a recorded change: `SetStatusAsync`,
which requires a reason for anything that ends the term of office, takes an effective date
separate from when the clerk typed it, writes an append-only `ChiefChange`, and sets
`IsActive` to follow the standing. There is a test for the old behaviour specifically, and the
HTTP pass posts `AppointmentStatus=2` to the edit form and confirms the leader is still
active.

A suspension deliberately does **not** end the term. A suspended leader still holds the
position — which is precisely why a regent can be appointed alongside them — so suspending
keeps them in the register with a Suspended badge. `eAppointmentStatus.PendingRecognition`
was appended to the end of the enum (never inserted, which would silently renumber every
stored status) and is not an ending either: it is a leader already serving while the province
has yet to issue recognition.

### Succession: proposed is not recognised

`ChiefSuccession` hangs off the **council**, not the person, because the position outlives
whoever holds it. A successor is recorded as `Proposed`; recognition is a separate, deliberate
step that names the recognising authority and refuses to proceed without it. The status is
`[BindNever]` on the view model *and* forced in the service, because conflating a name put
forward with a recognised leader is exactly how a contested succession becomes a fact in the
register. Posting `Status=1` to the propose form is verified to store `Proposed`.

One pending proposal per position: two competing names at once is a dispute, and the register
says so rather than quietly holding both. Settling one — recognised, declined or disputed —
frees the position for another name, and a settled succession cannot be settled again.

### A unique index that does not punish the dead

`IDNumber` was indexed but not uniquely, so two concurrent registrations could both pass the
service's duplicate check. It is now `IX_Chief_TenantId_IDNumber_Active`, unique and filtered
on `IsActive = 1 AND IDNumber IS NOT NULL`. The filter matters: a leader who has left office
must not hold their ID number hostage, because the same person can be recognised again, and a
null ID (several seeded placeholder chiefs have one) must not collide. The service's own
checks were widened to match the index — they were stricter than the database, which would
have refused a legitimate re-registration with a message about a leader who left years ago.

The migration carries guard SQL rather than a backfill: `THROW 50050` if two serving leaders
already share an ID number, `THROW 50051` if a lineage is longer than the new 500-character
limit. It refuses to run and says why, instead of surfacing as a duplicate-key error or
silently truncating. Both guards were exercised on a fresh database built from the whole
migration chain.

### Tests

28 new tests, 195 in the suite, all passing. Five mutations were applied to `ChiefService` at
once to prove the suite bites:

| Mutation | Caught by |
| --- | --- |
| Re-add `chief.AppointmentStatus = chiefViewModel.AppointmentStatus` to the edit path | `Correcting_a_record_cannot_quietly_end_a_leaders_term` |
| Add `Suspended` to `EndsTenure` | `A_suspension_does_not_end_a_leaders_term` |
| Take the successor's status from the posted model | `A_successor_is_recorded_as_proposed_whatever_was_posted` |
| Drop `&& c.IsActive` from the duplicate-ID check | `A_former_leaders_id_number_is_free_again` |
| Skip the title-change history write | `A_change_of_title_is_recorded` |

Five mutations, five failures, each in the test written for it, and the other 190 stayed
green. Reverted and re-run clean.

### Verified over HTTP

A throwaway database built from the whole migration chain, not `tms_local`, because the
bootstrap seeder never resets an existing administrator's password and `tms_local` already
has one. Registered a leader through the real form and confirmed all four previously-dead
columns held their values; corrected the record and confirmed the title change reached the
history and the display name; posted a retirement with no reason and got the refusal; posted
a suspension and confirmed the leader still serves; proposed a successor with `Status=1` and
confirmed it stored as proposed; was refused a second proposal, then refused recognition
without an authority, then recognised properly; walked every filter; retired the leader, saw
them leave the register and appear under `Former`, and re-registered the same ID number
successfully. The throwaway database and twenty orphaned `tms_test_*` databases from earlier
runs were dropped afterwards. `tms_local` was not opened.

### Still open in this module

The 46 that remain are mostly the three things flagged at assessment as not belonging here:
the plot approval workflow (39–44), dispute resolution (45–49), levies (50–52), the **meeting
register (53–57) — the third module to ask for one**, and Module 04's referred matters seen
from the other side (58–62). What is genuinely Chief and still missing: delegation (34–37),
leadership levels and higher authority (11, 12), the signature control (63–65), documents (16,
69, 72), the community-member link (2, 3), address and photograph (6, 9), and acting or regent
arrangements (18, 19).

Requirements 80, 92 and 93 are row-level authorisation again — **shared with Module 01's 91,
Module 02's 43 and Module 04's 47**. Four modules have now asked for it. It is the single
largest piece of deferred work in the project and it gets more expensive every slice.

## 2026-12-06 — Chief Phase C: the leadership position, and what it governs

Phases A and B fixed the chief's record and the chief's standing. Phase C is about the
**position** — which is a different thing, outlives whoever holds it, and turned out to be
where the real defect was. Module 05 moves from 24 / 26 / 46 to 30 / 22 / 44 of 96.

### What Phase B got wrong

Phase B recorded requirement 70, "record a vacant leadership position", as Done, on this
reasoning: a status that ends the term clears `IsActive`, the leader drops out of the register
of serving leaders, so the position has no serving incumbent. That is true about the *person*
and says nothing about the *position*.

`TraditionalCouncil.ChiefId` was a required, uniquely-indexed column. So:

- ending a chief's term left the council still naming them as its leader;
- the retired chief therefore kept the council's entire jurisdiction — every village, section
  and headman beneath it;
- a successor could not be installed, because the column was both required and unique;
- and the council's own update path has **never** touched `ChiefId`, so there was no way to
  change who leads a council by any route at all.

This was not hypothetical. `tms_local` held it: *Bakoena Traditional Council*, led on paper by
*Kgosi Lerato Mofokeng*, `AppointmentStatus = Retired`. Checked before writing a line of this
slice, and it is the reason the slice is shaped the way it is.

A claim about one entity is not a claim about its neighbours. Phase B's test asserted that
retiring a leader emptied the register; it did not ask what the council thought.

### The position can now be vacant, and can change hands

`ChiefId` is nullable. The unique index becomes
`IX_TraditionalCouncil_ChiefId_Occupied`, filtered on `ChiefId IS NOT NULL` — one chief leads
one council, and any number of councils may be vacant at once, which a plain unique index on a
required column could not express.

`SetStatusAsync` now vacates the seat as part of the same transaction that ends the term, so a
vacancy can never be recorded without the change that caused it. `InstallLeaderAsync` is the
only way a seat is filled. It refuses an occupied one and says to end the incumbent's term
first, because a handover that silently displaced a serving chief would leave no record of
their leaving — that is requirement 26, enforced rather than assumed.

Recognising a successor who has a leader record installs them. Where the seat cannot be
filled, the recognition still stands and the clerk is told so in the same breath, rather than
left to discover that nothing changed hands.

`CouncilLeadershipChange` is append-only and hangs off the position. Outgoing set and incoming
null is a vacating; the reverse is an installation; both set is a handover. That is
requirement 27, and it is the half requirement 74 said was missing.

### Term Expired did not end a term

`EndsTenure` listed Resigned, Retired, Deceased and Dismissed. `TermExpired` was absent — it
was added for councillors, whose terms have an end date, and a chief's appointment has none
(requirement 17). But it is in the dropdown, so a clerk could record a leader as term-expired
and that leader kept the seat, the jurisdiction and their ID number. A term that has run out
has ended. Added, with a test.

### The jurisdiction read

Requirements 20, 22, 24, 25, 28 and 32, and the assessment was right that this was the
cheapest group in the module: `Chief` → `TraditionalCouncil` → `Village` → `VillageSection`,
and `Headsman` → `HeadmanJurisdiction`, were all in place and nothing read them from the
leader's side. `GetJurisdictionAsync` is a projection, not new structure.

It shows the council, its villages with their section and traditional-ward counts, the headmen
with the villages each holds, and — requirement 24 — the villages with **no** headman, which
were previously indistinguishable from attended ones. A headman holding two sections of one
village counts once in that village; getting that wrong would double the count for any village
that had been carefully subdivided, so it has its own test.

A leader holding no seat gets an empty jurisdiction rather than an error, and the screen says
why. The jurisdiction follows the position: install a successor and it is theirs, not the
retired leader's. Also tested.

**Neither screen is scoped to the signed-in chief**, so 28 and 32 stay Partial. That is the
row-level authorisation gap, now recorded against four modules.

### Migration

Nullable widening and a filtered index are both safe, so there is no guard on the way up — but
there is a **backfill**, because the data this change exists for is already wrong. Councils
whose named leader has an ends-tenure status are vacated, and each gets a
`CouncilLeadershipChange` row attributed to `Migration (Chief Phase C)` with a reason, so the
correction is visible rather than silent.

The `Down` guard throws 50060: making the column required again cannot work while a seat is
empty, and emptying seats is the point of the migration. Said in words rather than left to
surface as a failed `ALTER COLUMN`.

### Tests

23 new tests, 218 in the suite, all passing. Seven mutations applied to `ChiefService` at once
produced 15 failures, each targeted mutation caught by the test written for it:

| Mutation | Caught by |
| --- | --- |
| Don't vacate the seat when a term ends | `Ending_a_leaders_term_vacates_the_position_they_held` |
| Drop `TermExpired` from `EndsTenure` | `A_term_that_expired_vacates_the_position` |
| Allow installing over an occupied seat | `A_leader_cannot_be_installed_over_a_serving_one` |
| Don't install on recognition | `Recognising_a_successor_installs_them_into_the_position` |
| Drop `.Distinct()` from the headman counts | `A_headman_over_two_sections_of_one_village_counts_once` |
| Drop the `IsActive` filter on villages | `Closed_villages_and_withdrawn_jurisdictions_are_left_out` |
| Allow one chief to hold two positions | `A_leader_cannot_hold_two_positions` |

Reverted and re-run clean at 218.

### Verified over HTTP

The migration was tested the way it will actually run: a throwaway database brought up to the
*previous* migration, seeded with the exact broken shape (one council led by a retired chief,
one properly led), then migrated. The retired leader's council was vacated with a history row
naming them; the properly-led council was untouched. Rolling back then threw 50060 as
intended.

Then the application, on a second throwaway database: registered two leaders, gave one a
council with two villages, two sections and a headman, and loaded the jurisdiction panel — two
villages, two sections, one headman, and *Qholaqhoe* flagged as having none. Retired that
leader: the seat vacated, the vacancy panel appeared on the register, and the retired leader's
page now says they hold no position. Tried to reinstate them (refused — recorded as retired),
installed the other leader (accepted), watched the vacancy panel clear, read the position
history and got both events newest-first with their reasons, and confirmed the jurisdiction
had moved to the new leader. Finally tried to install a third leader over the serving one and
was refused.

Both throwaway databases and the orphaned `tms_test_*` databases were dropped afterwards.
**`tms_local` was read once, to confirm the defect, and never written.**

### A mistake worth recording

While updating `REQUIREMENTS-CHIEF.md` I wrote a shell loop with `IFS='|'` to rewrite table
rows, and it overwrote all 96 rows with one of them. Restored with `git checkout --` from the
Phase A/B commit and redone with the editor, one row at a time. This is the fourth time in
this project that clever in-place text manipulation from the shell has damaged a file, against
zero times for the editing tool. The rule is now simple: structured files get edited, not
scripted.

### Still open in this module

44 remain, still mostly the modules this one borrows: the plot workflow (39–44), dispute
resolution (45–49), levies (50–52), the meeting register (53–57) and Module 04's referred
matters (58–62).

Genuinely Chief and still missing, in the order I would take them:

1. **Acting and regent arrangements (18, 19)** — the natural Phase D. It pairs with the
   suspension that Phase B deliberately left non-terminal: a suspended leader keeps the seat,
   which is precisely when a regent is needed, and nothing can express that yet.
2. **Leadership levels and higher authority (11, 12)** — no explicit rank and no
   self-reference, so a king above a senior traditional leader cannot be stated.
3. **Documents (16, 69, 72)** — three rows waiting on one upload pattern.
4. **The community-member link (2, 3)**, address and photograph (6, 9).

And row-level authorisation (80, 92, 93), which four modules have now asked for.

## 2026-12-06 — Council Members Phases A and B, built together (Module 03)

The least-built module so far. Four of the service's five methods were
`throw new NotImplementedException()`: a registered member could not be read by id, listed,
corrected or removed. The only write was the create path, and its single guard asked the
wrong question of the wrong table. Module 03 moves from 5 / 17 / 55 to **31 / 15 / 31** of
77.

### The guard that had never once worked

```csharp
var exists = await _context.CouncilMembers.DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(
    tc => tc.Name == traditionalCouncilMemberViewModel.Name);

if (exists) return new ValidationResponse("council members with this name already exists");
```

The generic argument is `TraditionalCouncil`. It asked whether a *council* existed whose
**name** equalled the **member's** name. Two live consequences: a member whose name happened
to match a council's was refused with a message saying a member of that name already existed,
which was false; and two identical members both registered, because the check that purported
to stop duplicates had never been able to see a member record at all.

A type parameter that compiles is not a type parameter that is right. This one typechecked
perfectly — `Name` exists on both entities — which is exactly why it survived.

### The create path assigned an entity from the post

```csharp
CommunityMember = traditionalCouncilMemberViewModel.CommunityMember,
```

The same over-posting vector found on `TraditionalCouncilViewModel` in Module 02: the view
model carried a `CommunityMember` **entity**, so a crafted post sent a whole new resident into
the graph alongside the appointment. The property is gone from the view model, and nothing is
assigned from a post except scalars. `[BindNever]` on the eleven properties the server owns.

A validation failure was also `throw new InvalidOperationException(...)` — so the one error
the module could produce reached the user as a 500. `ModelState` was never checked.

### Who owns a member's name

The requirement is to appoint an existing resident *and* not duplicate their personal
information, and the old form did both wrongly at once: it offered a resident dropdown and
then asked for the name again as free text beside it.

The rule now, documented on the entity: **a linked `CommunityMember` is the source of truth**
for name, identification, contact and address. The membership carries its own particulars
only for someone who is not on the residents' register. A membership that names a resident
*and* supplies its own particulars is refused; so is one that supplies neither. `Name` on the
membership is a deliberate denormalised display cache, resolved by the service, and labelled
as such so the next reader does not take it for input.

### Status, history and the seat

`MembershipStatus` reuses `eAppointmentStatus` — no second enum, and the service accepts
exactly the seven statuses the specification names and refuses the rest. `Dismissed` serves
"Removed"; its display name was left alone because the Chief and Councillor screens share the
enum.

`EndsMembership` lists Resigned, Retired, Deceased, Dismissed and TermExpired. **Suspended is
deliberately absent**: a suspended member has not lost their seat, so their position stays
occupied and their identification number stays claimed. That is the opposite of the Chief
Phase C lesson — there, `TermExpired` was missing from `EndsTenure` and should not have been.
Each status has to be reasoned about on its own; there is no list to copy.

Reinstatement is the only route back to Active, and only from Suspended. A member who
resigned, retired, was removed or died is a new appointment, not a reinstatement, and an
expired term is renewed rather than re-flagged — each refused with a message saying which.

`MasterData.CouncilMembershipChange` is append-only, keyed on the membership, and carries an
`Authority` column the `ChiefChange` shape does not have, because requirement 46 makes
suspension and removal subject to procedure *and authority*. `AppendChangeAsync` deliberately
does **not** save: the change and its history land in one `SaveChanges` or neither.

### Single occupancy, enforced twice

`IX_CouncilMembers_Council_Position_Occupied` is unique and filtered on
`[IsActive] = 1 AND [Position] IN (1, 2, 3, 4, 6)` — the five offices only one person may
hold. The service refuses first and names the holder; the index holds even against SQL written
by hand. The same for a resident holding two current memberships, and for a non-resident's
identification number.

The ordinal list in that filter is generated from `CouncilPositionRules.SingleOccupantOrdinals`
rather than typed into the migration, so the rule has one home. The service, the index filter
and the views all read it from there.

### I reversed my own recommendation on configurable positions

The assessment leaned to a `CouncilPosition` table over completing the enum. I built the enum.

A table closes requirement 9 — "configure available council positions" — only if someone can
use it to add a position, which means an admin screen. Without one, a table is an enum with a
slower lookup and a seeding migration, and requirement 9 would have been marked **Done** while
nobody could configure anything. That is precisely the dishonest Done the requirements
register exists to catch, and I nearly wrote it myself.

So `DeputySecretary` was appended at ordinal **6** — not inserted in its natural place after
Secretary, which would have renumbered Treasurer and Elder in every stored row — display names
were added, and **requirement 9 stays Partial**. The table's real payoff is requirement 24,
responsibilities attached to a position rather than to a person, which is Phase C work.

### A bug the tests caught in my own code

`ApplyContactDetails` built a new `ContactDetails` and hung it off the navigation property.
The repository's `Update` marks the whole graph `Modified`, so the brand-new child became an
`UPDATE` against a row that did not exist, and correcting a member's phone number failed. The
helpers are now async and `CreateEntityAsync` the child explicitly before attaching it.

This is the fourth time the graph-wide `Modified` has produced a defect in a different
service. It is not a quirk of this module.

### The migration

Four guards, each verified to fire by seeding the condition into a throwaway database:

| | Refuses |
| --- | --- |
| `THROW 50070` | a `Name` over 200 characters, which the new cap would truncate |
| `THROW 50071` | `Notes` over 1000, the same |
| `THROW 50072` | a single-occupant position already held by several members, naming each council and position |
| `THROW 50073` | the same resident already holding two current memberships |

Guard 50072 was itself buggy on the first attempt — `STRING_AGG(CONCAT(..., COUNT(*)), '; ')`
is an aggregate inside an aggregate, SQL error 130. Caught only because the guard was tested
by making it fire rather than by reading it. A guard that has never fired is not a guard.

The backfill: `MembershipStatus` from `IsActive`, `TCM-` references by
`ROW_NUMBER() OVER (PARTITION BY [TenantId] ...)`, `Name` resolved from `MasterData.Members`
where blank, one `Appointment` history row per membership, and one `Status` row per inactive
membership whose reason says plainly that the cause "was not captured and cannot be
recovered" — rather than inventing a resignation nobody recorded. All indexes are created
*after* the backfill. `Down` begins with `THROW 50074` if any history exists: a down migration
that silently discards the audit trail is worse than one that refuses.

### Verification

The suite grows **218 → 264**, all passing. Then ten mutations, every one caught, 30 distinct
failures: dropping the duplicate-membership check (2 failures), not enforcing single occupancy
(4), treating Suspended as ending the membership (2), letting a resident also carry own
particulars (1), always setting `IsActive = true` (9), only finding terms already marked
expired (1), hardcoding the actor (7), allowing a delete and a future appointment date (2),
and renewing an expired term into an occupied seat (1). All reverted with the editor, suite
re-confirmed at 264.

Over HTTP, against a throwaway `tms_mig_check` built to the *previous* migration and then
migrated forward: all six register filter variants, the profile, the history endpoint, a
second chairperson **refused** with the message reaching the screen intact, a secretary
accepted as `TCM-00003`, and a resignation writing both the status and its history row with
the signed-in user as the actor.

**`tms_local` was not touched.** The app auto-migrates on startup, so the verification
instance was pointed at the throwaway deliberately; `tms_local` is still at
`CouncilLeadershipVacancy` and the migration will apply there, guards and all, the first time
you run the app.

### Screens that did not exist

There was no `Views/CouncilMembers` folder. The only registration form lived in a modal on the
Council Office page; the only place a member was ever read was the council detail page, which
rendered the entity collection carried on the council's view model.

Now: a register with filters, composition tiles, a vacant-offices table that appoints straight
into the named seat, and an expired-terms alert; and a member profile with the full history and
four action modals. The Council Office buttons link to the register and the obsolete modal is
gone — along with the script block that fed it, which would otherwise have null-dereferenced
and broken the rest of that page's JavaScript.

The council detail page's "Stability" tile — `Math.Min(100, (yearsActive * 2) + (membersCount
* 1.5))`, labelled "Composite Score" — is deleted. It was not a measurement of anything and it
was presented as one. A membership count that links to the register replaces it.

### Left open, deliberately

- **Requirement 41 is half-closed.** Vacancies in the five named offices are derived — never
  stored, because the departure that created the vacancy is already in the history and a
  stored vacancy is a second thing to keep in step. A vacancy among *ordinary member* seats
  cannot be expressed at all, because nothing records how many seats a council has. That needs
  the composition decision (requirement 67).
- **46, 47, 48 and 74 stay Partial** for stated reasons: no approval step, no document upload,
  and no scoping of who may do what to which council's members.
- **Row-level authorisation is now shared across five modules** and is the largest piece of
  unclaimed work in the system. Five Partials in this module wait on it.
- `tms_local` still holds *Kgosi Lerato Mofokeng* with `AppointmentStatus = Retired` and
  `IsActive = 1` — pre-Phase-B legacy data that the Chief Phase B migration never backfilled.
  They still appear in the register of serving leaders with no "Former" badge, and their
  identification number remains claimed by the filtered unique index. The fix is one statement
  and belongs in a migration. Offered, not written.

## 2026-12-06 — Registration could record someone as departed and still serving

Offered as a one-statement backfill for a stale `tms_local` row. It was not that. The row was
a symptom; the defect is live and in the code.

`ChiefService` and `CouncillorService` both took `AppointmentStatus` straight from the form and
then hardcoded `IsActive = true`. So registering a leader or councillor as retired, resigned,
deceased, dismissed or term-expired produced a row whose status said the tenure had ended and
whose `IsActive` said it had not. Such a person stayed in the register of serving office
holders with no "Former" badge, kept their identification number claimed by the duplicate
index, and was treated as in office by any path trusting `IsActive` alone.

Both edit paths were already correct — `ChiefService` line 367 refuses to take status from the
edit form, deliberately — and `SetStatusAsync` has always set both columns together. Only
registration was wrong, which is why it survived: every test exercised the status *change*.

`IsActive` now follows the standing at registration, via the same `EndsTenure` / `LeavesOffice`
predicates the status-change paths use. Registering someone whose tenure has already ended is
still allowed, because capturing a predecessor for the historical record is legitimate. What is
no longer allowed is the two columns disagreeing.

### The ward consequence

Worse on the councillor side. The ward assignment written at registration is substantive and
open-ended, and `IX` on ward occupancy is filtered on exactly `EndedOn IS NULL AND
IsSubstantive = 1 AND IsActive = 1`. A councillor captured as resigned therefore took a live
ward seat and **held it against the person actually serving**, and the refusal surfaced when
the real councillor was registered rather than at the bad row. A departed councillor now takes
no ward.

### Why the record was not simply deleted

The stale row is seed data (`CreatedBy = 'Seed'`, a hand-typed GUID), so deleting it was the
obvious move and I checked what it would cost first. `Headsman.ChiefId` is `CASCADE`: removing
that one chief would have silently deleted **both** headsmen in the database — every one there
is — and collided with the `NO_ACTION` FK from the `CouncilLeadershipChange` row that records
their departure. A retired chief is also exactly the historical record requirement 71 exists to
retain. The row stays; one `UPDATE` settles it.

Chief Phase C's migration had already vacated the council seat and written the leadership
change. What it missed was `IsActive` and a `ChiefChange` row.

### Headsmen have the fields and no rule

`Headsman` carries `AppointmentStatus` and `IsActive` and **nothing links them** — no
`IsActive = !…` anywhere in `HeadsmenService`, and no status-change path at all. So a headsman
can be recorded as retired and keep serving, and there is no history table. That is a missing
feature rather than a drift, and it belongs to the Headman module's Phase B. Not fixed here.

Suite 264 → 283. Three mutations — hardcoding `IsActive` in each service, and dropping the
ward guard — produced 11 failures between them.

## 2026-12-06 — Headman standing and history

The last of the three leader modules to carry a standing with nothing behind it. `Headsman`
had `AppointmentStatus` and `IsActive` and **nothing linking them**, no path to change a
standing, and no history table. So the only way to move a standing was the edit form, which
moved the column alone — a silent way to end someone's tenure.

`tms_local` held the consequence: **both** headmen in the database recorded as Retired, both
still flagged active, between them still holding three villages. A retired headman who still
administers a village is not a cosmetic defect — the village register showed a serving headman
who was not one.

### What was wrong, in four places

1. **Registration** hardcoded `IsActive = true` while taking the standing off the form, the
   same defect fixed in `ChiefService` and `CouncillorService` in the previous commit.
2. **The edit form** carried `AppointmentStatus` through to the entity. Both the chief and the
   councillor services deliberately refuse this; this one did not. It is now ignored there,
   and a standing moves only through `SetStatusAsync`.
3. **There was no `SetStatusAsync`.** Now there is, and it moves four things in one save: the
   standing, `IsActive`, the jurisdictions, and the history.
4. **The duplicate-ID check ignored the standing.** `ChiefService` scopes its check to
   `IsActive`, matching the filtered index; the headman check did not, so a departed headman
   blocked a later record for the same person. Found by a test, not by reading.

### The jurisdictions go with the tenure

This is the part that made it worth a slice rather than a one-line fix. Ending a tenure now
releases every jurisdiction the headman still holds, each release its own history row, so the
record says which areas fell vacant and when. Suspension deliberately does **not** release
them: a suspended headman has not lost the office. The same reasoning as the council member's
seat, and the opposite of the Chief Phase C lesson about `TermExpired` — each status has to be
reasoned about on its own.

### `HeadsmanChange`

Append-only, `NoAction` on the FK, with the same `Authority` column the council membership
record has: a headman is appointed by a senior traditional leader, so a removal is somebody's
decision and the register should say whose. `AppendChangeAsync` does not save, so the change
and its record land together or neither.

Also added `IX_Headsman_TenantId_IDNumber_Active`, filtered on `IsActive` — a **new** rule, so
the migration checks the existing data against it first and refuses by name rather than letting
the index creation fail obscurely.

### The migration, and a bug verification caught in it

Three guards, each proved by seeding the condition into a throwaway database and watching it
fire:

| | Refuses |
| --- | --- |
| `THROW 50080` | more than one *serving* headman sharing an identification number, naming each clash |
| `THROW 50081` | the reverse drift — inactive but a standing that says serving. The migration will not guess which column is right |
| `THROW 50082` | a `Down` that would destroy recorded history, ignoring the rows the migration wrote itself |

The backfill writes an `Appointment` row for every headman, a `Status` row for every ended
tenure whose reason says plainly that the cause was never captured, and a `Jurisdiction` row
for each area released.

**The bug.** I had the `IsActive` update first and the history rows after. `ModifiedOn` is the
only evidence this database holds of *when* a tenure ended — a poor proxy, but the only one —
and setting it to the migration's timestamp first destroyed it before the history could read
it. The first verification run showed a tenure last touched on 15 October recorded as having
ended today. Reordered so the history is written from the data as it stands and the correction
runs last. This would not have been caught by reading the SQL; it needed a seeded date and a
look at the output.

### Verification

Suite 283 → 304. Four mutations — hardcoding `IsActive`, dropping the jurisdiction release,
dropping the reason requirement, and letting the edit form move the standing — produced 9
failures, each mutation caught by a different test.

`tms_local` was not touched: still at `CouncilLeadershipVacancy`, and the migration will apply
there with its guards the first time the app runs. The 43 orphaned `tms_test_*` databases left
behind by earlier failed runs were dropped; the harness only cleans up after a passing run.

### Still open in this module

No screen for any of it yet — `SetStatusAsync` and `GetHistoryAsync` have no controller action
or view, so the standing can be changed correctly but only through the service. `Views/Headsmen`
has one file, `Index.cshtml`. That is the next piece, and it is deliberately not bundled here:
this commit is the correctness fix, and the screens are a slice of their own.

## 2026-12-06 — Headman screens

The standing and history landed in the previous commit with no way to reach them: a clerk
could not end a tenure correctly because the only path was the service. This is that screen.

- `SetStatus` and `History` actions on `HeadsmenController`, both antiforgery-protected,
  validation failures reported as TempData rather than thrown.
- The register now shows the standing by its **display name** on a badge that means something
  — green for serving, amber for suspended, grey with a "Former" tag for a tenure that has
  ended. It was the raw enum name on a grey badge for everyone, so a retired headman looked
  identical to a serving one.
- A "Change standing" modal, offered only for headmen who are actually serving, which **says
  out loud** that ending a tenure releases every jurisdiction and needs a reason — rather than
  letting the clerk discover it afterwards. A suspension says the opposite, for the same
  reason.
- A read-only history panel, loaded from the JSON endpoint, with the reason, the authority,
  the effective date and who recorded it.
- The footer counts serving and former separately instead of a bare total.

### Two things found while building it

**`HeadsmenViewModel.Chief` is a `Chief` entity on a model that two POST actions bind.** The
same over-posting vector found on three other view models. Nothing was exploitable because the
service has only ever assigned `ChiefId`, but the property was bindable, so a crafted post
could push a whole chief graph into the model. `[BindNever]` on it, and on `Jurisdictions` and
the new `IsActive`.

**`IsActive` was never projected.** The register listed every headman and had no way to tell a
serving one from a departed one, because the column never reached the view model. That is why
the badge was uniform grey.

### A runtime error caught before it shipped

I first wrote the script as `@section Scripts { … }`. `_Layout.cshtml` defines **no** Scripts
section, and a section that is declared but never rendered throws at runtime — and Razor
compiles clean, so the build said nothing. Every other view in this project puts its script
inline inside the section element; this one now does too. Worth remembering: a green build is
not evidence that a view renders.

### Verification

Over HTTP against a throwaway database: the register renders one serving headman with a
"Change standing" button and one former with none and no jurisdictions; ending a tenure with
no reason is refused and leaves the headman serving; with a reason it retires them, releases
the village, and writes both the status and the jurisdiction rows with the authority and the
effective date; the history endpoint returns both. Suite unchanged at 304 — this commit adds
no service behaviour, only the way to reach it.

`tms_local` untouched.

---

## Module 03 Phase C — configurable positions, multiple positions, responsibilities

Requirements 9, 10, 11, 18, 19, 24, 39 and 40. Eight closed, and the module moves from
31 Done / 15 Partial / 31 Missing to **39 / 14 / 24** of 77.

### What the module could not do

- The positions were an **enum**, so requirement 9 — that they be configurable — could not be
  met without a deployment, and requirement 24 could not be met at all, because an enum
  member carries no responsibilities.
- A member held **exactly one** position, because it was a column. So requirement 19 had no
  answer, and requirements 39 and 40 — acting appointments, with commencement and expiry —
  had nowhere to live. Two positions would have meant two membership rows, which collides
  with requirement 21's rule that one person has one current membership.
- Requirements 10 and 11 were simply absent. Every member looked the same however they came
  to hold their seat.

### The design, and the reversal in the middle of it

I began by moving occupancy wholly onto the new join table, and reversed. The reason is
worth keeping, because it will come up again:

> Single occupancy (requirement 20) is guaranteed by a **filtered unique index**, and a
> filtered index cannot reference another table. The rule can therefore only be expressed
> over values the indexed row carries itself.

Rewriting the occupancy path would have put 46 Phase A and B tests at risk and traded a
database-level guarantee for a service-level check. So:

- `TraditionalCouncilMembers.Position` **stays authoritative** for the substantive seat, with
  `IX_CouncilMembers_Council_Position_Occupied` untouched.
- Every substantive seat is **mirrored** into `CouncilMemberPosition`, which carries
  denormalised `TraditionalCouncilId` and `IsSingleOccupant` for its own filtered unique
  index to read. The mirror is what lets an additional or acting holding be checked against a
  substantive one in one place.
- `CouncilPosition.LegacyOrdinal` ties each seeded position back to the enum member stored
  memberships hold.

The cost is two things that have to agree. `MirrorSubstantiveAsync` writes the column and the
mirror in the same save; the migration verifies they agree before it finishes; and a position
added after deployment has no ordinal, so it can be held as an additional position but not as
a substantive seat. `CouncilPositionRules.SeededPositions` is now the single list the
migration, the startup seeder and the tests work from, so the rows and the enum cannot drift.

`ICouncilPositionService` is a service of its own rather than more methods on
`TraditionalCouncilMembersService`. A membership is about a person — who they are, whether
they are serving. This is about the structure of the council — what positions exist, what each
carries, who holds what. Different subjects, different lifetimes, and the membership service
is already the largest in the codebase.

### Three real bugs, two of them found only by verification

**1. A check constraint that is not valid T-SQL.** I wrote the "exactly one owner" rule the
readable way:

```
([CouncilPositionId] IS NULL) <> ([TraditionalCouncilMemberId] IS NULL)
```

SQL Server has no boolean value type: `IS NULL` yields a *predicate*, which cannot be compared
to another predicate. This is a syntax error at `CREATE TABLE`, so it broke `EnsureCreated`
and **all 34 new tests failed identically** — and it would have broken the migration. It is
now a sum of `CASE` expressions. The tests caught this one before anything else did.

**2. A startup seeder that could not see the tenant it was seeding for.** Positions are
per-tenant; the migration seeds every tenant that exists when it runs, and
`EnsureCouncilPositionsAsync` was added so that a tenant created later still gets them. I
called it *before* `SaveChangesAsync`, so on the first run of an empty database it read the
tenants back out of the database and the brand-new default tenant — sitting unsaved in the
change tracker — was invisible to it. The log said `council positions seeded: 0` on a database
that had just created a tenant with none. No test caught this; the startup log did. Moved
after the save: `Seeded 7 council positions across 2 tenants`, and `0` on the next boot.

**3. A resigned member still acting as chairperson for four more months.**
`ReleasePositionsAsync` closed holdings matching `HeldUntil IS NULL`. An acting appointment
**always** has an end date — that is requirement 39's whole point — so the release walked
straight past it. Over HTTP, a secretary who resigned on 5 December was left acting as
chairperson until 31 March. The filter is now `HeldUntil IS NULL OR HeldUntil > endedOn`, so a
later date is brought forward to the departure; a holding that already ended is left alone,
because its own date and reason are the record of what happened. Both cases now have tests,
and the first one fails when the old filter is put back.

The second and third are the ones worth noting: the unit tests were green and the suite
mutation-tested when both were present. Verification found them, not the tests.

### The migration

`20261206084301_CouncilPositionsAndResponsibilities`, hand-finished after scaffolding (and
scaffolded only after a successful build, per the earlier lesson — only the snapshot changed,
no committed migration was touched).

Three refusal guards before anything runs: `THROW 50090` if any of the three tables already
exists, `50091` if `CouncilMembers` is missing its `Position` or `TenantId`, `50092` if
`Authentication.Tenant` is absent. Then the schema, then the seed of the seven positions
across every tenant, then the mirror of every **serving** member's substantive seat — former
members are deliberately left out, or a departed member would be put back on the composition
holding a single-occupant seat.

Then four verification guards, which are the point of the exercise: every tenant holding
memberships has all seven seeded positions (`50093`); every current membership has exactly one
open substantive holding (`50094`); no open holding disagrees with its position about single
occupancy (`50095`); no holding is scoped to a different council or tenant than its membership
(`50096`).

### Verification

Applied to a throwaway seeded at the previous migration with two serving members and one
resigned. The backfill mirrored both serving seats with their real appointment dates
(2024-01-15, 2024-02-01), mirrored the resigned treasurer nowhere — `0` holdings for former
members — and all four verification guards passed. `THROW 50090` fires when re-run against the
same schema. The constraint is stored in its valid form and the three filtered unique indexes
are in place.

Over HTTP, signed in, against that database: the positions screen renders all seven as
standard, five marked one-holder; a council's own position is added and listed; a duplicate
name is refused with the message reaching the screen intact; an additional position is
recorded; the chairpersonship is refused to a second member and names the holder; acting with
no end date is refused; acting **while** the chair is substantively held is accepted, and the
screen shows Substantive, Additional and Acting side by side; a responsibility of the position
and one of the person both appear on the member's screen, each labelled by source; retiring a
position that is still held is refused and says by how many; ending the substantive holding
from the holdings screen is refused and points at the membership; a change of position closes
the old mirror with a reason and opens the new one; and a resignation closes both the
substantive seat and the acting one on the departure date.

Suite **304 → 339**, all passing. Twelve deliberate mutations: ten caught at once, and the two
survivors each exposed something real — an untested fallback (the substantive seat held without
a mirror, which the mirror normally answers for) and a test that passed only because the check
constraint was doing the service's job. Both now covered and both proven to bite.

`tms_local` untouched; it is still at `CouncilLeadershipVacancy` and will apply both pending
migrations, with their guards, the first time the app runs against it.

---

## Module 03 Phase D — place, office, and a leader who also serves (requirements 7, 25, 28)

Three requirements, six nullable columns on `TraditionalCouncilMembers`, and two rules that
had to be settled before any of it could be written down.

### The association is not the residence

Requirement 7 asks that a member be associated with a village, section or ward. The obvious
reading is wrong. `CommunityMember` already carries a **required** `VillageId` and `WardId` —
where the person lives — and requirement 3 says a person's particulars live in one place.
So the temptation was to read the member's village off their resident record and call 7 done.

It is a different fact. A resident of Ga-Mphahlele may perfectly well be the council's member
*for* Ga-Molepo; councils allocate members to areas, and the allocation is a decision the
council makes, not a consequence of where somebody sleeps. Treating them as one would assert
something nobody at the council ever said, and it would also leave requirement 67 ("one member
per village") nothing to count, since it would be counting residences.

So the membership carries its own `VillageId`, `VillageSectionId` and `WardId`, the profile
shows them **beside** the residence with both labelled and a note when they differ, and the
migration performs **no backfill**. That last point is the one worth keeping: a backfill would
have written a claim into every existing row, and afterwards nothing could distinguish a
village the council chose from a village copied in by a migration.

### Three identity sources, not two

Requirement 28 — a traditional leader may also serve as a member — was marked Partial on the
grounds that "nothing forbids it". That was true and useless: the only way to record it was to
type the chief's name and identification number into the membership by hand, producing a second
version of a person the system already held, which is exactly what requirement 3 forbids. The
requirements file also said 28 would need `Chief.CommunityMemberId` from Module 05. It did not.
The membership points at the `Chief` row directly, so the leader's particulars are read from the
record that owns them without Module 05 having to link a chief to a resident first.

The membership is now held by exactly one of three things — a registered resident, the council's
senior traditional leader, or one of his headmen:

```
CK_CouncilMembers_OneIdentitySource
(CASE WHEN [CommunityMemberId] IS NULL THEN 0 ELSE 1 END
 + CASE WHEN [ChiefId]          IS NULL THEN 0 ELSE 1 END
 + CASE WHEN [HeadsmanId]       IS NULL THEN 0 ELSE 1 END) <= 1
```

`<= 1` and not `= 1`, because a member who is on no register and holds no leadership is still a
member and still carries their own particulars. The sum-of-`CASE` form is the lesson from Phase
C: SQL Server has no boolean value type, so `(a IS NULL) <> (b IS NULL)` is a syntax error.

Everything that follows from "one identity source" was then applied consistently:

- **Particulars.** The block that writes `FullName`, `LastName`, `IDNumber`, contact details and
  address now runs only when there is no identity source *at all*. A chief's ID number is no more
  welcome on the membership than a resident's.
- **Duplicates.** `FindActiveMembershipAsync` gained the two leader keys, so a leader gets the
  same one-current-membership-per-council guarantee a resident and an identification number
  already had, backed by `IX_CouncilMembers_Council_Chief_Active` and
  `IX_CouncilMembers_Council_Headsman_Active` (both filtered unique on `IsActive = 1`).
- **Who holds the seat is not a correction.** The edit path already pinned the council, the
  resident link and the position against the stored row; the leader link joined them. Swapping
  one leader for another on a standing membership is a different person serving on the council,
  with the first person's appointment history still attached.
- **The leader must be the council's own.** The chief must be the one the council's record points
  at; a headman must serve under that chief and must still be in office.

### One query behind both the picker and the refusal

The place and leader choices come from `GetPlaceChoicesAsync` **on the membership service**, not
from the village, ward, office and leadership services. That is not where they naturally live,
and it is deliberate: the service refuses a village of another council, a section of another
village, an undeclared ward, an office of another council and a leader outside the council's own
leadership. A picker filled from anywhere else can offer a choice the save then refuses, which
reads to the user as the system being broken.

Where the two sides were tempted to disagree, the choice was made explicitly rather than left to
drift:

- **An inactive chief** is offered and accepted. The council's own `ChiefId` is the authority on
  who its senior traditional leader is, so neither side filters on `Chief.IsActive`.
- **A headman who has left office** is left out of the picker *and* refused by the service. The
  refusal was added to match the picker, not the other way round.

A ward also has no name of its own — `Ward` carries `Number` and `MunicipalityId`, no `Name` —
so it is rendered as "Ward 7, Lepelle-Nkumpi"; "Ward 7" alone is ambiguous across municipalities.

### Verification

The migration (`20261206132553_CouncilMemberPlacesAndLeaders`) was applied to a throwaway seeded
at the previous migration, with two councils, two villages, a section, a declared and an
undeclared ward, an office, a chief, a headman and a serving member. Three guards refuse a
half-applied or mismatched schema (`50100`–`50102`) and three verify what was built
(`50103`–`50105`); `THROW 50101` was confirmed to fire on a re-run.

Ten inserts were then run against that database directly, to prove the rules live in the
database and not only in the service. The first attempt **proved nothing**: it used positions 2
and 6, both single-occupant, so every refusal came from Phase B's occupancy index rather than
from anything new — two of the checks were passing for the wrong reason, which only showed up
because the error message was printed rather than assumed. Re-run on position 0 (Ordinary
Council Member, which admits several), each refusal named its own rule: both leaders at once →
`CK_CouncilMembers_OneIdentitySource`; a section with no village →
`CK_CouncilMembers_SectionNeedsVillage`; the same chief twice →
`IX_CouncilMembers_Council_Chief_Active`; the same headman twice →
`IX_CouncilMembers_Council_Headsman_Active`. The chief on another council, a departed membership
alongside a current one, and a section with its own village were all correctly accepted. A
village belonging to another council was **accepted by the database**, as expected — a foreign
key only says the village exists — which is why the service has to refuse it.

Over HTTP, signed in, on a second throwaway: all six pickers render; the undeclared ward is
absent from the ward list while the declared one shows with its municipality; both leaders are
offered, each labelled; a member is registered with village, section, ward and office; the chief
and a headman are each registered as members with no particulars of their own; a second
membership for the chief is refused by name; a section of the wrong village, a section with no
village and an undeclared ward are each refused by their own message; two leaders at once and a
leader alongside typed particulars are both refused. The three profiles show the right badge
("Senior Traditional Leader", "Headman", none) and the right area block. A correction moved a
member's village, section and ward and cleared the office — and the same post carried a crafted
`HeadsmanId`, which was **ignored**, with no Headman badge appearing: the pinning holds through
the real form.

Suite **341 → 372**, all passing. Thirteen deliberate mutations, eleven caught at once. Of the
remaining two, one was a mistake in how I batched them rather than a survivor: disabling the
chief duplicate check looked uncaught only because another mutation in the same batch allowed
the chief's ID number onto the membership, so the ID-number check caught the duplicate instead.
Isolated, it fails, and the failure message is itself informative — `"An unexpected error
occurred while record…"` — confirming that the filtered index is the backstop while the service
check is what produces a refusal a user can read. **The lesson: mutations whose targets are not
provably disjoint must be run one at a time.**

The one genuine survivor was a weak test. Removing the leader link from the fields the edit path
pins left the stored columns untouched — they are never written on a correction — but resolved
the member's **displayed name** from the leader in the post, so the membership would have read
"Mr Lerato Lerato" while the chief still held the seat: a record contradicting itself. The test
now asserts the stored name and has been proven to fail without the pinning.

`tms_local` untouched throughout; both throwaways dropped afterwards, and it remains the only
`tms*` database on the instance. It is still at `CouncilLeadershipVacancy` and will apply all
three pending migrations, with their guards, the first time the app runs against it.

Requirement 26 (membership versus employment at an office) is **still Missing** and was not
touched. Requirement 25 gives the membership side; the employment side needs an employment
record of its own — a post, an appointment, a contract — and inventing one would be guessing at
a module nobody has specified.

## Module 03 Phase E — search, filters, register statistics, the consolidated profile (requirements 62, 63, 66, 70)

The first phase of this module that stored nothing. No entity changed, no migration was written,
and `tms_local`'s schema is where Phase D left it. Everything here is a read over what A to D
already wrote, which is why it was mistaken for the cheap phase.

**Requirement 63 — the five filters.** Appointment type and village became filterable the moment
Phases C and D gave them columns, so those two are ordinary predicates. Term is not: a term of
office is two nullable dates, and "expired" is a comparison against today rather than a value in
a column. `eCouncilTermFilter` therefore asks five questions — any, running, expired, open-ended,
not recorded — and is the **only** enum in `Shared.cs` that is safe to reorder, because nothing
stores it; the file's append-only rule is written per-enum and this one says so explicitly. The
village list comes from `GetPlaceChoicesAsync`, the same method the register's own pickers use, so
a village offered as a filter is a village the register can actually hold.

**Requirement 62 — a fourth search key.** A membership held by a chief or a headman carries no
identification number of its own by Phase D's design, so searching for a senior traditional leader
by their identification number found nothing. The search now reaches through to the leader's
record.

**Requirement 66 — all three halves.** Composition gained a breakdown by appointment route that
lists every route including the ones at zero (a route nobody uses is a finding, not a blank) and a
count of seats held by traditional leaders. Representation counts members per village of the
council and orders the unrepresented first, while members with no village recorded are reported
separately as a gap in the record rather than folded into a village. Demographics read gender,
disability, population group, age band and length of residence from `CommunityMember` for members
on the residents' register, and gender from the `Chief` row for a senior traditional leader.

**The identification number is deliberately not mined.** It encodes sex and a birth date and would
have filled every gap at once. Refused on two grounds: it converts a validation rule into a source
of demographic fact nobody at the council asserted, and the century digit makes the birth date a
guess. Instead every figure states its own denominator — "of 2 on the residents' register", "of 3
known" — because the three sources a membership can have know different amounts about different
people, and `NotRecorded` is reported rather than absorbed.

**Requirement 70 — a pre-existing gap, found in passing.** `MemberIncludes` had never loaded
`CommunityMember.ContactDetails` or `CommunityMember.Address`. The profile read those two
navigations and so rendered a blank contact number, email and residential address for exactly the
members whose records held them — every member on the residents' register. Fixed, with the panel
now labelled "From their community member record" so the provenance is visible. Positions held and
current duties were added to the profile from `GetMemberResponsibilitiesAsync`, which closes
requirements 18 and 24's display side. 70 stays **Partial** on committees (22) and documents
(15–17) alone, neither of which exists anywhere in the system.

**Three errors, two of them mine.**

1. `CommunityMember.YearOfDwellership` is a **calendar year**, fed from the community member
   form's year of occupancy — not a count of years. My first median reported the median *year*
   under a "years in the area" label, so 2008 read as a length of time. Found by reading the test
   harness's default of 2000 and then confirming the field's real use. It is now
   `today.Year - YearOfDwellership`, with a year in the future treated as a capture error and left
   out rather than counted as a negative stay; the test asserts the figure is under 100, which the
   broken version could never satisfy.
2. `years[years.Count / 2]` is not a median — it returns the upper of two middles. The test caught
   it: expected 10, got 20. It now averages the two middles with `MidpointRounding.AwayFromZero`,
   and why is commented.
3. `DisabilityKnown` was doing double duty as the denominator for population group, so the screen
   would have read "Population group — of 4 with a disability answer". Renamed `OnResidentsRegister`,
   which is what it actually counts.

**A test that passed for the wrong reason**, caught by mutation 4 rather than by review: flipping
the running-term predicate from `TermEnd >= today` to `< today` made the filter return the
**expired** member instead, and `Assert.Single` could not tell the difference. The assertions now
identify each returned member by its term dates, and the mutation fails. A flaw in the test builder
came out of the same mutation — `TermStart = termStart ?? new DateTime(2024, 2, 1)` meant the
"no term recorded" case silently got a term start — and it now takes the value as given.

Suite **372 → 388**, all passing. **Sixteen deliberate mutations, all caught**, run strictly one at
a time per Phase D's lesson. Two needed a second pass: one after the test above was tightened, one
after a malformed replacement produced a double `return` and failed to build.

**Verified over HTTP**, signed in, on a throwaway seeded with a council, three villages (one left
deliberately unrepresented), an office, a declared ward, a chief, and two registered residents with
contrasting demographics. All six filter controls render with full option lists. Each new filter
narrows correctly on its own — village, each of the five term questions, each of the four
appointment routes — and in combination: Lenting with a running term returns nobody, Lenting with an
expired term returns the one member, and searching the chief's identification number finds his
membership. The village badges link to the village filter and the links carry the right ids. The
representation panel names Mogoto with its zero first, says "1 of 3 villages have no member
answering for it", and reports the chief separately as not associated with a village. The route
panel shows Designated at 0 alongside the three routes in use, and one traditional leader serving.
The demographics panel's figures were each checked by hand against the seeded rows: the median of
10 and 25 years renders as 18, the age bands land in 36-45 and 56-65, and every denominator is the
right one. The resident's profile shows her contact details and address with the provenance label;
the chief's degrades to em-dashes with his name and identification number still read from his own
record; and the duties panel renders from **both** of its sources, each labelled "(Position)" or
"(Member)".

**Four seed-data errors of my own** cost most of the verification time and none of them was a code
defect: a stale council id printed by a partially-terminated earlier run, the whole name put in
`FullName` so `ToDisplayName` rendered the surname twice, gender ordinals I assumed started at 1,
and — the instructive one — `TenantId` omitted from the `Location.Addresses` insert, which left the
rows at all-zeros so the global query filter excluded them and the address came back null while the
correctly-tenanted contact details came through. That was the tenant isolation doing its job, and
it is worth remembering as a diagnosis next time a navigation is inexplicably null. The table names
also differ from the entity names throughout — `MasterData.Members`, `MasterData.Contacts`,
`Location.Addresses` — which is now recorded here rather than rediscovered.

`tms_local` untouched throughout and never connected to; the throwaway was dropped afterwards and
`tms_local` is again the only `tms*` database on the instance. It is still at
`CouncilLeadershipVacancy` and will apply the pending migrations, with their guards, the first time
the app runs against it.

Requirement 67 (potential non-compliance with composition requirements) remains **Missing** and is
now purely a decision: nothing in the system records what the composition requirements are. Phase E
built the three things it will want to count against — leader-held seats, members per village with
the unrepresented named, and the gender and age figures — so when the rule is stated, 67 is a
comparison rather than a build. It also still blocks the other half of requirement 41.

## Module 03 requirement 67 — what a council's composition must be, and where it is not

The requirement that stayed Missing through four phases, for a reason worth keeping in view:
nothing in the system recorded what the composition requirements *were*. Phase E had built
every figure to count against — seats held by traditional leaders, members per village with
the unrepresented named, gender, the appointment route — and a figure is not a finding until
something says what the figure ought to be.

**The decision, and why it was not "hard-code the statute".** The question put was whether
there is a statutory composition to model. There is, and modelling it as constants would
still have been wrong, for three reasons that only emerged from looking it up:

- The statute does not state one set of numbers that holds everywhere. The requirement that at
  least a third of a council's members be women carries an express proviso that a **lower**
  threshold may be determined for a particular council where too few women are available. The
  threshold is therefore a fact about one council, set by somebody with authority to set it.
- The council's size is not in the statute at all. It comes from a formula published by the
  Minister against the size of the community, so it differs council by council and cannot be
  derived in code.
- The Act is contested. In *Mogale and Others v Speaker of the National Assembly*
  (30 May 2023) the Constitutional Court declared the Traditional and Khoi-San Leadership Act
  3 of 2019 invalid for want of public participation and suspended the declaration for
  twenty-four months. That period ran out in May 2025 and the replacement Bill was published
  for comment in November 2024. Numbers compiled into a service would have this system assert
  a legal position Parliament has not settled, in every tenant, silently, with no record of
  who decided it.

Attempts to fetch the statutory text failed throughout — SAFLII and lawlibrary returned 403,
the gov.za and PMG PDFs had no readable text layer, and no PDF renderer is installed here — so
the figures above come from search results and summaries rather than from the Act as fetched.
That is **recorded as a limitation, not presented as verified**, and it is a further reason the
numbers live in a row somebody fills in rather than in code: nothing in this system now
asserts them.

**What was built.** `CouncilCompositionRule` — one row per council, enforced by
`IX_CouncilCompositionRule_Council_Active` (unique, filtered on `IsActive`, so a withdrawn
determination stays for the record without blocking its replacement). Every threshold is
nullable, and a null threshold is **not zero**: it means the requirement has not been recorded
and its check does not run. Two check constraints: `CK_CouncilCompositionRule_SizeOrder`
because a minimum above a maximum is not a stricter rule but one nothing can satisfy, and
`CK_CouncilCompositionRule_Percentages`. `DeterminedBy` and `DeterminedOn` carry the authority,
because a threshold nobody can account for is worse than no threshold.

`CouncilComplianceService` judges rather than counts. It takes the composition the membership
service produced as an argument instead of querying the members itself, so there is exactly one
place in the system that knows how to count a council and the figures on the screen are the
figures the findings come from. One figure had to be added to the composition for it:
`SeniorTraditionalLeaderSeated`, which is deliberately **not** `TraditionalLeaders > 0` — that
count includes headmen, and a council can have several of those seated while the leader who
chairs it ex officio is absent from the register altogether. A test exists purely to hold that
distinction.

**Three things the design turns on.**

1. **No requirements recorded is not compliance.** A council with no rule row produces no
   findings, and a screen reporting that as a clean bill of health would be the most misleading
   thing this feature could do. `HasRequirements` is reported separately and `IsCompliant` is
   false until at least one check has actually run. Two tests and two mutations exist only to
   keep that true.
2. **The requirement's word is "potential".** A council whose members' genders are half
   unrecorded cannot be told it falls short of a gender threshold — the unrecorded half might
   all be women. So `Breach` ("Not met") is reserved for a shortfall that holds after every
   unrecorded member is counted in the council's favour, and anything the records merely fail
   to establish is `Unestablished` ("Cannot be confirmed"). The two call for different actions:
   capture the data, or appoint somebody. The same reasoning makes an absent senior traditional
   leader never an established breach — he sits ex officio, so his absence is far more often a
   membership nobody captured — and makes a village gap unconfirmed whenever some member has no
   village recorded, since one of them may already answer for the village reported empty.
3. **A skipped check is reported, not hidden.** All six say why they did not run, so a blank
   threshold cannot read as a pass.

**An honest caveat that runs the other way**, stated in the finding itself rather than buried:
`AppointmentType` is a non-nullable column defaulting to the enum's zero, which is `Elected`. A
membership captured before the route existed therefore reads as elected, so the elected-share
check **under-reports** shortfalls rather than over-reporting them. Left as a caveat rather than
fixed, because making the column nullable would need a backfill decision of exactly the kind
Phase D refused.

Rounding is up, and deliberately so: a third of seven members is 2.33, and a council with two
women does not have a third of its members being women. Rounding down would let a council sit
one short of every threshold and be reported compliant. The arithmetic is integer rather than
`Math.Ceiling` over doubles so there is no floating-point edge that passes by luck. A test
pins 33% and 34% of three members either side of the boundary.

**Two errors of my own in the build, both caught by the tests.**

1. `dotnet ef migrations remove` deleted the **committed Phase D migration** rather than the
   empty one I had just scaffolded, and the first scaffold came out empty because `--no-build`
   had used a stale assembly. Restored from the commit with `git checkout --`, then rebuilt and
   scaffolded properly. Worth remembering: `migrations remove` is not a safe undo of a *failed*
   add.
2. The shared `FindRuleAsync` used the repository's default, which is `AsNoTracking`. A detached
   row loses its shadow `TenantId`, so saving one back wrote an empty tenant and the row
   vanished behind the tenant query filter — four tests failed with the service's generic
   "unexpected error". The module's own convention is `asNoTracking: false` on every write path;
   the helper now takes a `forUpdate` flag and says why in one place.

**A test that was wrong rather than code that was wrong**: `Assert.DoesNotContain("Chairperson,")`
over the vacancy sentence passed for the wrong reason, because "Deputy Chairperson," contains
"Chairperson,". It now asserts over the vacancy list by enum member and pins the count at four.
Writing it the first way would have passed whichever position was named.

Suite **388 → 426**, all passing. **Twenty-five deliberate mutations, every one caught**, run
one at a time against a pristine copy so no two could cover for each other. Two of them needed
a second attempt for a flaw in my sweep script rather than in the tests: the literals spanned a
newline and the replacement works line by line. The sweep also drove one test to be written
before the mutation that would have exposed it — nothing asserted a council sitting *exactly*
on its determined maximum, so an off-by-one in that comparison would have passed every other
size test in the file; the test was added first and the mutation then failed as it should.

The migration was applied to a throwaway sitting at the **previous** migration rather than to a
fresh database, which is the path `tms_local` will take. Its own verification SQL passed, the
filtered unique index came out both unique and filtered (`([IsActive]=(1))`), both check
constraints are present and enabled, all nineteen columns are there, and guard `50111` was
confirmed to fire on a re-run.

**Verified over HTTP**, signed in, on a throwaway seeded at the previous migration and then
migrated. All three panel states were driven: a council with nothing recorded reads "no
composition requirements recorded ... not the same as the council being compliant"; with a
minimum of 6, a 50% women threshold, a 40% elected threshold and all three flags set, the six
findings came out ordered established-first, each with its denominator, and the two the design
says must never be established were the two that were not — village representation, because one
member had no village recorded, and the leader's seat, because he sits ex officio; amended to
requirements the council meets, the panel goes green and **still** reports the three it could
not check. The form round-trips its values, and the elected threshold rendered value="33"
against placeholder="40", which is what proves the statutory placeholder is not being stored as
though somebody had chosen it. A minimum of 20 against a maximum of 10 was refused by name with
the stored row unchanged, and withdrawing returned the panel to "nothing recorded" while
leaving the row deactivated rather than deleted.

**The HTTP pass earned its keep.** It found one thing 38 tests and 25 mutations had not: the
women finding printed "… would be needed even if every member whose gender is unrecorded were a
woman" when **no** member's gender was unrecorded. Not false, but a vacuous hedge in precisely
the case a council with well-kept records is in, and the sort of sentence that makes a reader
trust the rest of the screen less. The detail now has three forms for the three situations, and
the test asserts the clause is absent when nothing is unrecorded. Worth recording as the
argument for driving a screen even when the service is thoroughly covered: the tests asserted
that the sentence contained "even if", which is exactly the wrong thing to have pinned.

Seeding for that check turned up more of the same friction and it is recorded here so it is not
rediscovered a fourth time: **`Location.Municipality` and `Location.Ward` are tenant-exempt**
and have no `TenantId` column at all, while every `MasterData` table and `Location.Addresses`
require one. Several tables also carry required columns an entity-shaped insert would not
predict — `Municipality` needs `Category`, `Province`, `Code` and `AreaSquareMeter`; `Chief`
needs `InstalledDate`, `IsGovernmentRecognized`, `AppointmentStatus` and `Tribe`; `Villages`
needs `FoundedDate`, `Language`, `Culture`, `Tribe`, `LandHectares`, `Population`, `Latitude`
and `Longitude`. A seed for this module should start from
`SELECT ... FROM sys.columns WHERE is_nullable = 0` rather than from the entity.

`tms_local` was never connected to; the throwaway was dropped and it is again the only `tms*`
database on the instance.

## Where multitenancy actually stands (asked 2026-12-06, answered from the code)

Two different things get called multitenancy in this system, and only one of them is built.
Worth writing down because the gap between them is the largest piece of unclaimed work in the
project, and the question keeps coming back.

**1. Tenant isolation — built, and working.** `TenantModelConfiguration.ApplyTenantIsolation`
gives every non-exempt entity a shadow `TenantId`, an index on it, and a global query filter.
The tenant comes from a `tenantId` claim written at sign-in from `UserAccount.TenantId`
(`Security/TenantContext.cs`). This is not theoretical: it bit during requirement 67's seeding,
when a `Location.Addresses` insert that omitted `TenantId` left the rows at all-zeros and the
filter hid them, so a member's address rendered blank while the data sat in the table. That is
the isolation doing its job.

**2. Council scoping inside a tenant — does not exist at all.** This is the chain people mean
when they ask: one Traditional Council, its chiefs, its council members, its community members,
its villages.

**The tenant is not the council.** `Tenant` carries a name, a contact email, a status and
product keys — it is a licensing concept, an installation or customer. `tms_local` currently
holds **one tenant containing two councils**. So `TenantId` separates customers, not councils,
and no amount of tenant filtering will scope a clerk to their own council.

**How far the data model is.** Eight tables carry a direct `TraditionalCouncilId`:
`Villages`, `Offices`, `CouncilMembers`, `CouncilMemberPosition`, `CouncilCompositionRule`,
`TraditionalCouncilMunicipalWard`, `CouncilLeadershipChange`, `ChiefSuccession`. Those are
answerable in one hop. The two interesting cases are not:

- **Community members reach a council indirectly.** `Members` has `VillageId` and `WardId` but
  no council column, so a resident's council is `Members.VillageId → Villages.TraditionalCouncilId`
  — one forward join, workable, but it means a resident's council *follows their village* and
  changes when the village does.
- **Chiefs reach a council backwards, and headmen twice backwards.** `Chief` has **no** council
  column whatsoever; the link is `TraditionalCouncil.ChiefId` pointing the other way. A unique
  index over `ChiefId` means a chief belongs to at most one council, so it is at least
  unambiguous — but every "whose council is this chief's?" query runs against the direction the
  schema was built for. `Headsman` has only `ChiefId`, so it is two hops, both backwards. This
  is also why requirement 28 needed `ResolveLeaderIdentityAsync` to check the council's own
  `ChiefId` rather than asking the chief.

**The single missing link, and it is the one that matters.** `UserAccount` has `TenantId` and
**no** `TraditionalCouncilId`. Nothing in the system records which council a user belongs to,
and a search for any council-scoping tied to the signed-in user returns nothing. Every screen
therefore takes `councilId` from the query string and trusts it. **A signed-in clerk of council
A can read and write council B's members by editing the URL.** The tenant filter stops them
reaching another customer's data; nothing stops them reaching another council's inside their
own tenant.

That is a different kind of gap from everything else on the backlog. Committees, meetings,
documents and exports are absent features. This is a present feature that trusts the address
bar, and it is Phase H — shared with Module 01's 91, Module 02's 43, Module 04's 47 and Module
05's 80, 92 and 93, plus 34, 48, 73, 74 and 75 in this module.

**The recommendation, which is not "do all of Phase H".** Split it:

1. *The cheap half, and it is genuinely cheap*: a council (or councils) on `UserAccount`, a
   claim minted beside the existing `tenantId` one, and a current-council accessor alongside
   `TenantContext`. Then enforce it in **one** module — 03, which is freshest and now has the
   most coverage — as the proven pattern.
2. *The expensive half*: rolling that pattern through the other four modules, plus deciding how
   the two indirect ownership cases above are expressed uniformly.

Doing step 1 converts Phase H from a five-module cliff into a recipe, and closes the worst of
the exposure in the module most likely to be demonstrated. It gets more expensive every module
that passes, which is now five.

## Phase H, first half: a user now belongs to a council (2026-12-06)

The section above says what was wrong. This is what was built, and what it does not yet cover.

**The missing fact, recorded.** `UserAccount` gains a nullable `TraditionalCouncilId`. Nullable
because **null means "not confined to one council"**, which is exactly what the administrators
who exist today are — so the migration backfills nothing and changes no behaviour on its own.
Confinement begins when somebody assigns a council to an account. The alternative, guessing
each account's council from its tenant, is only correct in a tenant holding one council and
would have confined administrators by accident in every tenant holding more.

**The claim.** `ICouncilContext` / `CouncilContext` read a `councilId` claim, minted at sign-in
beside the existing `tenantId` one and **only when the account has a council** — writing an
empty Guid instead of omitting the claim would have confined every administrator to a council
that does not exist and emptied the application for them.

**Reads: a conjunct on the existing filter, not a filter of its own.** EF Core 8 allows an
entity type exactly one query filter, and a second `HasQueryFilter` call replaces the first
*silently*. A council filter added as its own configuration would therefore have discarded
tenant isolation altogether — a much larger hole than the one being closed. So the council
predicate is ANDed into `TenantModelConfiguration`'s filter, and the two scopes compose:
suppressing one does not lift the other, which is also why `ICouncilFilterSource.IsSuppressed`
is implemented explicitly rather than sharing the tenant's property.

`CouncilModelConfiguration` holds the list, and **it is an allow-list, which is deliberately the
opposite of the tenant exemption deny-list.** Tenant isolation can fail safe by scoping
everything unnamed, because a tenant is a hard boundary. Council scoping cannot: most entities
have no council column, and two of the ones that matter are reached indirectly — a resident's
council follows their village, and a chief's council is recorded the other way round, on
`TraditionalCouncil.ChiefId`. So entities are opted in once both the column and the meaning
have been checked. This slice lists Module 03's seven, including `TraditionalCouncil` itself
keyed on its own primary key, without which a confined clerk would still be offered every
council in the register's picker and would select one only to be shown an empty screen.

**Writes: refused, not filtered, and not stamped.** EF Core does not apply query filters to
inserts, and an update can move a row between councils, so the filter alone would have let a
form post write into another council and then merely hidden the result from the person who
wrote it — leaving that council holding a record nobody there created, which is worse than
refusing. `ApplicationDbContext.RefuseCouncilEscape` checks both `Added` and `Modified`, and
for a modified row the **original** value as well as the new one: taking one of this council's
rows out is as much an escape as reaching into another's. The council is deliberately *not*
stamped the way the tenant is — a tenant is implicit in who you are, while a council is a
choice the form makes among several a user may legitimately have, so the right answer to a
wrong one is to refuse it and say so, not to silently rewrite what was asked for.

**Two mechanisms, and the honest division of labour between them.** The save-time refusal is
the guarantee: central, unbypassable, and it covers every entity and every module. What it
cannot do is explain itself — it throws, and a service's generic catch reports "an unexpected
error occurred", which is both unhelpful and untrue of the most expected outcome there is. So
`CouncilScope.Refuse` is checked first on the two write paths a form post carries a council
into, and gives a sentence a clerk can act on. Belt and braces, with the braces holding.

**What the tests found that the design had assumed.** `GetMembershipHistoryAsync` queried the
change table straight by membership identifier, so it never passed through the membership's
filters: a confined clerk could not open another council's member but could read their entire
history — the positions they held, who suspended them, and why. The change table carries no
council of its own, and the plan had written it off as "reached through an entity that is
already filtered", which was true of `GetMemberResponsibilitiesAsync` and simply not true
here. It now resolves the membership first. **Every child table reached by a parent's
identifier needs that check written, not assumed**, and that is the generalisable lesson of
this phase rather than anything about the filter itself.

**What this does not cover, stated plainly.**

- **Module 03 only.** Modules 01, 02, 04 and 05 are additions to one dictionary, which is the
  point of proving it here first, but they are not done. `Village` would scope cleanly and was
  left out precisely because four modules read it.
- **`CouncilPosition` cannot be scoped** — it is configured per tenant and has no council
  column. A test pins that as a decision rather than an oversight.
- **Nothing assigns a council to an account yet.** There is no screen for it; it is a column
  and a claim. Until an administrator sets it, every account behaves exactly as before, which
  is why this is safe to land and also why it closes nothing on its own in production.
- **`AppointmentType` under-reporting and the other Phase E caveats are untouched.** This phase
  is about who may see a record, not what the record says.

### Phase H verification, and the two things it found

**Tests.** 23 new tests in `CouncilScopeTests`, 448 passing overall. **28 single mutations**, run
one at a time; 27 caught, and the honest accounting of the rest matters more than the number:

- **Five survived the first pass, and every one was a real gap in the tests, not an equivalence.**
  The save-time refusal was never exercised for *inserts* at all — the service's own friendly
  check refused first, so the guarantee behind it was untested; the composition requirements were
  protected only by the council lookup, so removing them from the confined list changed nothing;
  the history test seeded no member in the clerk's own council, so a lookup that ignored its
  identifier entirely found nobody and the test passed for the wrong reason; the original-value
  check had no case only it could catch; and both suppression paths were untested because the
  test fake never suppressed. All five now have tests, and all five mutations are caught.
- **One survives and is left to survive.** `IsScoped`'s `?? false` can be mutated to `?? true`
  with no observable effect, because when no council context is supplied the suppression
  property is already true and satisfies the filter alone. That is a genuine equivalence, and
  the code now says so rather than leaving a reader to think both guards are load-bearing.
- **Three "caught" results in the first sweep were the sweep's own fault.** The driver split its
  mutation list on `|`, and three mutations contained `||`, so they were mangled into code that
  did not compile and scored as catches. Re-run with another separator, two of them survived and
  exposed the suppression gap above. **A build failure is not a catch, and a mutation harness
  that cannot tell the difference will quietly flatter the suite.**

**HTTP.** All of it driven against a throwaway `tms_httph`: the migration applied on the real
startup path with its verification SQL passing and its objects confirmed in `sys.columns`,
`sys.foreign_keys` and `sys.indexes`; a confined clerk's register opens on their own council and
shows one council in place of the picker; naming the other council in the query string returns
nothing; the other council's member cannot be opened by identifier; both cross-council writes are
refused by name — "You can only record members for your own traditional council" and the same for
composition requirements — with nothing written; and unconfining the account restores all three
members, both councils and the "All councils" option.

**It found two things the tests could not.**

1. **A confined clerk could not register a member at all** whenever the next membership
   reference was already taken by a council they cannot see. The reference is unique per
   *tenant*, but the count it is derived from and the collision check both became
   council-filtered, so a clerk whose council held one member generated `TCM-00002` while
   another council already had it, all 25 candidates looked free, and the unique index refused
   the save as "an unexpected error occurred". Ordinary registration, broken outright, by a
   change that was only supposed to restrict reading. `ResolveReferenceAsync` now suppresses
   **council** filtering only — the tenant filter stays, because the tenant is the uniqueness
   domain — and that is the first concrete reason the two suppressions had to be separate things
   rather than one shared flag. There is now a test that arranges two councils with overlapping
   numbering, and it fails without the fix.
2. **Assigning a council does not take effect until the user signs in again.** The claim lives
   in the cookie, so a session that was already open keeps the access it had. Confirmed
   deliberately: with the council set in the database, the old cookie still listed the other
   council's member; the new sign-in did not. That is acceptable for *granting* a council and
   **not** acceptable as a way to *revoke* access, and it needs a decision when accounts get a
   screen — the options are refreshing the claim per request from the database, or signing the
   user out when their council changes.

**A process note, since it cost twenty minutes.** The app was restarted twice against a stale
`ForekBase.Application.dll`: `dotnet build` on the web project reported success without copying
the rebuilt dependency, because the mutation sweep's own builds had left the timestamps looking
newer than the restored source. The fix appeared not to work and was nearly reverted. **When an
HTTP result contradicts a passing test, check what the running process is actually made of
before doubting the code** — comparing the assembly timestamps in `bin` against the source was
what settled it.

## Phase H, second half: the screen that confines an account, and requirement 41 finished (2026-12-07)

The first half built the confinement — the column, the claim, the query-filter conjunct and the
save-time refusal — and deliberately left it unreachable, because nothing set a council on an
account. This half makes it reachable, answers the question the first half left open about
revocation, and then closes the other half of requirement 41.

### The screen

`UserAccountService.AssignCouncilAsync` is the whole of it. It refuses an empty account id,
refuses a council the signed-in administrator cannot themselves see (`CouncilScope.Refuse`, the
same guard the member and composition services use), verifies the council exists rather than
writing an id that would leave the account seeing nothing, and reports "already confined" or
"already unconfined" when nothing changes — saying "confined" about a change nobody made would
leave an administrator believing they had just done something. Both ends of every change are
logged at information level, because "who confined this account, and when" is a question
somebody eventually asks.

**One decision pinned by a test rather than left implicit.** A confined administrator may still
*lift* a confinement, though they cannot hand out a council other than their own. It looks like
a hole and is not one: an account's confinement is not its permissions, and whoever reaches this
screen can already change roles. Refusing it would mean a clerk who confines the wrong colleague
cannot undo their own mistake.

The panel lives on the existing Assign Roles screen rather than a new one, with an explicit "Not
confined — sees every council" option, the current state in words, and a warning when it is the
administrator's own account. The user list carries a badge.

### The revocation question, answered

The first half recorded that assigning a council took effect only at the next sign-in, because
the claim lives in the cookie, and that this was tolerable for granting and wrong for revoking.
`CouncilClaimValidator` now runs on `OnValidatePrincipal`: one primary-key read per authenticated
request, comparing the cookie's `councilId` against the account's recorded council, and rejecting
the principal and signing the user out when they differ or the account is gone.

It **rejects rather than re-issues** on purpose. Re-issuing the cookie would be smoother and
would silently change what a signed-in person can see mid-session, with the screen in front of
them still showing records they can no longer open. Signing them out is the honest outcome.

The read has to suppress **tenant** filtering, because it runs inside the cookie handler before
the principal reaches `HttpContext.User`, so `TenantContext` cannot see a tenant claim yet and
every account would filter itself out of its own validation — signing every user out on their
next request. Sign-in suppresses it for exactly the same reason.

### Requirement 41's other half

Empty ordinary seats are now listed on the register beside the named offices, derived from
`CouncilCompositionRule.MaximumMembers` and never stored. Two things are worth recording about
the arithmetic:

- **The named offices are subtracted.** The determined size counts the whole council,
  office-holders included, so a vacant chairpersonship is already part of the shortfall. Listing
  it as a vacant office *and* counting it again among the ordinary seats would tell a council it
  has one more empty seat than it has. Twelve determined seats, one chairperson serving and four
  named offices vacant is **seven** empty ordinary seats, not eleven.
- **No determined size is not "no empty seats".** Where nothing has been recorded, the register
  says so in words. Silently showing no empty ordinary seats reads as a council at full strength,
  which is a different and false claim. `CouncilCompositionViewModel.DeterminedSize` exists so the
  screen can tell the two apart.

### Verification

- **461 tests passing** (457 before this half), including 10 on the account screen and 3 on the
  empty seats.
- **Mutation testing, one mutation at a time.** 11 mutations on `AssignCouncilAsync`: 9 caught,
  2 survived and both were real test gaps (no test for an empty account id; the lift's success
  message was never asserted) — both now have tests, and both re-run as caught. 8 mutations on
  the empty-seats code: 8 caught.
- **One documented equivalence, and a comment corrected because of it.** `asNoTracking: false`
  on the account read survives mutation, and genuinely cannot be caught: `UserAccount.TenantId`
  is a real mapped column with a real foreign key, not a shadow property, so detaching does not
  drop it. The comment claiming otherwise was wrong and has been rewritten to say why the
  convention is kept anyway. The test that existed to catch it now says honestly what it does
  catch.
- **One branch left uncovered, stated rather than papered over.** The `saveResult.IsError`
  branch survives mutation and has no test: forcing a save failure would need a seam the
  codebase does not have. It is uncovered, not equivalent.
- **The whole HTTP matrix driven against `tms_local`**: sign-in still works at all (the
  `OnValidatePrincipal` hook could have broken every request); the council panel renders with
  both councils; assignment succeeds and the badge appears; a confined clerk's register shows
  only their own council with the picker replaced by a fixed label and the other council's name
  absent from the page; **changing the confinement while the clerk was signed in bounced their
  next request to the sign-in page**, which is the behaviour the first half could not provide;
  lifting restores the picker and both councils; and the register shows "7 seats empty" against
  a determined size of 12, with the tile reading 11 empty seats in total.

### Two things the HTTP pass found

1. **`/Auth/AssignRoles` and `/Headsmen/Index` were returning HTTP 500 on every request, and had
   been for some time.** Both views define `@section Scripts` and **no shared layout rendered a
   Scripts section at all**, which fails the whole request with "the following sections have been
   defined but have not been rendered". Pre-existing, nothing to do with this change — but the
   screen this work extends was unreachable, which is why it surfaced now. Fixed once in
   `_Layout.cshtml` with `@await RenderSectionAsync("Scripts", required: false)`. **A view that
   nobody has opened is not a view that works**, and neither of these had a test that rendered it.
2. **A confined clerk can still see another council's residents in the "link a resident"
   picker.** Demonstrated, not theoretical: signed in as Mokoena's clerk, the resident dropdown
   listed Alice Mofokeng, who lives in a Bakoena village. This is the gap
   `CouncilModelConfiguration` already documents — a resident's council follows their village, so
   it is indirect and the entity is not in the council allow-list — but it is now reproducible
   rather than predicted. The member list itself is correctly filtered; the picker is not. Fixing
   it needs an indirect council predicate (a subquery through `Village`), which is a design
   question of its own and deliberately not bolted onto this change.

### The test data is now a file in the repository

`ForekBase.Infrastructure/Data/Seed/local-demo-data.sql` holds the demo data: a municipality, two
councils in one tenant (Bakoena with three villages and a determined size of 12, Mokoena with one
village and no determined size, so both branches of the empty-seats logic are visible), one member
in each, and a `clerk@forek.co.za` account confined to Mokoena. It is idempotent — every insert is
guarded, it never deletes and never updates anything changed by hand — and it copies the
administrator's stored password hash rather than containing any password text, so the clerk signs
in with the same password as the administrator and nothing secret is in the repository.

This replaces the habit of seeding a throwaway database per verification pass. One database,
`tms_local`, with the records left in place.

## The resident picker leak, closed (2026-12-07)

Yesterday's HTTP pass recorded that a confined clerk could still see another council's residents
in the "link a resident" picker, and left it as a design question. This is the answer.

### What it actually was

Two faults, not one, and only the first was about confinement.

1. **The picker offered every resident in the tenant, with nothing to say which council any of
   them lived under.** Signed in as Mokoena's clerk, four of Bakoena's residents sat in the list
   by name, indistinguishable from Mokoena's own.
2. **The save path never checked either.** `ResolveIdentityAsync` loaded the resident by id and
   took their name and ID number without once asking where they lived. So this was not only a
   leak of names: any resident in the tenant could be appointed to any council, and nothing said
   a word. That half affects an unconfined administrator too, and had nothing to do with Phase H.

### Why the obvious fix was wrong

The obvious fix is to refuse any resident who does not live under the council. A test stopped
it: `The_village_a_member_answers_for_is_not_where_they_live` exists to pin Phase D's decision
that **the association is not the residence** — a resident of one village may perfectly well be
the council's member *for* another.

Reading Phase D's own entry settles how far that goes. Its example is two villages; it says
nothing about two councils, and the test crosses a council boundary only because that is how the
fixture happened to be built. So the honest split is:

- **Confinement decides who may act,** which is Phase H's business and already justified. A
  confined user is offered their own council's residents and nobody else's, and is refused by
  name if they post an outsider's identifier directly.
- **Who may be appointed** is a question about traditional councils that nobody here has asked.
  An unconfined administrator keeps Phase D's latitude — but the outsiders are now **labelled
  with the council they live under**. Offering a name silently is what made this a leak;
  offering it marked is a choice somebody is making with their eyes open.

If the harder rule is wanted — that no council may ever appoint somebody living outside its
area — it is one condition, and it is a decision about the law, not about code.

### The thing that would have rotted

The first cut resolved each outsider's council with `includes: "Village,Village.TraditionalCouncil"`
and the confinement guard appeared to work. It was not the guard doing the work. `Village.TraditionalCouncil`
is a **required** navigation, so EF joins rather than left-joins it, and `TraditionalCouncil` *is*
council-filtered — so under confinement the outsiders were being dropped through the join.
Probed to be sure: two residents, two with `Village` included, **one** with
`Village.TraditionalCouncil`.

The mutation sweep is what exposed it. Removing the guard entirely changed nothing, because the
join was closing the door. That meant the guard was untested, and anybody who later dropped the
include to save a join would have reopened the leak with nothing failing. The council names are
now resolved from two plain reads instead, the guard is the only thing holding the door, and
removing it fails a test.

**The lesson worth keeping: a query filter reaches through a required navigation, so an include
can enforce a boundary by accident. A security property that holds because of a join's shape is
not a security property.**

### And one bug found only by driving it

With the fix in, Bakoena's own register offered two of **Bakoena's** residents back to Bakoena
labelled as outsiders. Their village, Mahlakeng, had `IsActive = 0`, and the list drew its "own"
residents from the picker's village list — which is filtered on `IsActive`, because an inactive
village may no longer be *chosen* as the area a member answers for. Whose resident somebody is
and which villages may still be chosen are different questions. The residents are now matched
against every village of the council, active or not. There is a test, it fails without the fix,
and Mahlakeng is seeded inactive on purpose so the case stays reachable by hand.

### Verification

- **465 tests**, four of them new: the council's own residents offered first and the outsiders
  labelled; a confined clerk offered nobody else's; a confined clerk refused when posting an
  outsider's id directly; a resident of an inactive village still counted as the council's own.
- **12 mutations, one at a time, all 12 caught** — after three survivors were fixed rather than
  explained away: the confinement guard (the join was covering for it, see above), the label's
  separator (my assertion could not see it), and the ordering of each group (one item in each,
  so unobservable until the fixture had two).
- **Over HTTP against `tms_local`**: as Mokoena's confined clerk the resident picker is empty,
  where it previously listed four of Bakoena's residents by name; as an unconfined administrator
  on Mokoena the same four are offered, each reading "— Bakoena Traditional Council"; and on
  Bakoena's own register its four residents are offered unlabelled, Mahlakeng's two included.

### A note on the suite and LocalDB

Two tests failed in the full run taken while the web app was still running — one in Module 02,
unrelated to anything changed — and took 55 and 43 seconds doing it. Both pass in isolation in
seven. The suite creates a database per test on the same LocalDB instance the app was holding
open, and under that contention the slow ones time out. **Do not take a failure from a run made
while the app is up at face value**: stop the app and re-run before believing it. With the app
stopped: 465 passed, 0 failed.

This is also an argument for the per-test databases the suite still creates, which is the one
piece of the "one database" instruction not yet addressed — those are test isolation rather than
a working database, and changing them is a separate decision.

## Module 03 Phase F — committees and subcommittees (requirements 22, 23, and 70's other half, 2026-12-07)

There was no committee anywhere in the codebase. A council could record who its members were
and which offices they held, but not that six of them sit on the finance committee and one of
them chairs it. Requirement 22 had nowhere to live; requirement 23 — positions *within* a
committee — had nothing to be a position within; and requirement 70, the consolidated profile,
could only ever answer half of what it claims to answer.

### The shape, and one decision that went the other way from Phase C

`CouncilCommittee` belongs to a council — unlike a position, which is configured once for the
whole tenant — and carries an optional `ParentCommitteeId`. **A subcommittee is a committee with
a parent, not a second kind of thing.** Requirement 23 does not describe a second entity, and
building one would have meant two tables, two services and two screens that have to agree with
each other forever. One level only, enforced in both directions: a subcommittee may not have
subcommittees, and a committee that already has them may not become one.

`CouncilCommitteeMember` seats **the membership, not the person**. Somebody appointed, departed
and appointed again years later does not inherit their predecessor's committee service.

**Committee positions are an enum, which is the opposite of what Phase C decided for council
positions, on purpose.** Requirement 9 asks in so many words that council positions be
configurable; nothing anywhere asks for configurable committee positions. Phase C paid for a
table, a service and a maintenance screen because a requirement demanded it. Building a second
catalogue here would have been inventing work and calling it consistency.

### What the database enforces, and what it cannot

Two filtered unique indexes: one current holder of each single-occupant committee position per
committee, and one current seat per member per committee. Both read denormalised columns
(`TraditionalCouncilId`, `IsSingleOccupant`) because a filtered index cannot reach another
table — the same reason `CouncilMemberPosition` carries them.

The rest is in the service, because **a unique index can say "not twice"; it cannot say "not
that member", "not any more" or "not that council"**: a member sits only on their own council's
committees; a membership that has ended takes no seat; a disbanded committee takes no new
members and nothing is filed under it; a subcommittee's parent must be of the same council; and
no seat starts before the committee existed.

### Ending a membership closes its committee seats, and why that code is not in the committee service

`ICouncilCommitteeService` was written with a `CloseSeatsForEndedMembershipAsync` on it. I
removed it before implementing it. The membership service already releases a departed member's
*position holdings* in a private method, inside its own `SaveChangesAsync` — so the committee
seats are released the same way, as `ReleaseCommitteeSeatsAsync` beside it. A call out to the
committee service would save separately, and a failure between the two saves would leave a
departed member sitting on committees with no record of why. One transaction, or the guarantee
is not a guarantee. A suspension is deliberately not an ending, so a suspended member keeps
their committee seats as they keep their council seat.

A seat that began *after* the closing date is closed on its own start date rather than written
with an end before its start — the member held it for no time at all, which is what the dates
then say.

### A bug the tests did not catch, found by reading my own screen

The committee screen renders each committee's seats straight off `CouncilCommitteeViewModel.Seats`.
`GetCommitteesAsync` never filled it — it filled a count instead. **Every committee on that
screen would have read "nobody has been seated on this committee" however many members sat on
it.** Thirty-six tests passed, because every one of them asked `GetCommitteeAsync`, the
single-committee read, which does load the seats.

Two loaders answering the same question is how that happens. There is now one, taking a
collection of committee identifiers, used by both reads — a thing cannot drift from itself. The
test that would have caught it asserts through the *list*, and I mutated the fix to prove it
bites.

### Two more things only the running screen showed

**The chairperson was listed below the ordinary members.** The seats were ordered on the raw
`eCommitteePosition` ordinal, and that enum numbers `Member` 0 so that it is the default of an
unset field — the same convention the council position enum follows for the same reason. **The
stored ordinal and the reading order are two different things.** The named offices are now
sorted ahead of the ordinary members explicitly. Thirty-six tests had nothing to say about it,
because none of them had two *serving* seats of different positions on one committee; the test
that now covers it seats the ordinary member first, so insertion order cannot be what makes it
pass.

**"the 1 seat still open on it have been closed."** The pluralisation handled `seat`/`seats`
and left the verb alone. Fixed, and the test now asserts the whole clause in both the singular
and the plural case rather than just the number — asserting `Contains("2 seats")` is what let
the verb through.

Neither of these is the kind of thing a test I wrote was ever going to catch, because both are
about what the page *reads like*, and I was the one deciding what to assert.

### A trap in my own mutation driver, worth knowing about

The driver copies the file to `.bak`, mutates, builds, tests, then restores with `mv`. **`mv`
restores the file with the `.bak`'s modification time, which is older than the edit that was
there before the run** — so MSBuild then sees an output newer than its source, decides nothing
has changed, and skips recompiling. The ordering fix above was in the source, passing in the
test run, and *absent from the running application*, which is how it survived to be found on
the page a second time.

Symptom to watch for: a fix that tests prove works but the app does not show. Cure: `touch` the
mutated sources and rebuild before trusting any binary. Verification was redone from a forced
rebuild and started with `dotnet run --no-build`, so there is no question about what was
serving the pages below.

### Verification

- **502 tests, 0 failures** (the whole suite, with the app stopped — see the LocalDB note in
  the previous entry). 37 of them are Phase F's.
- **28 mutations, one at a time, all 28 caught, no survivors.** Every refusal above, both
  date clamps, the denormalised `IsSingleOccupant`, the ordering of the profile's seats, the
  membership-end hook, the two lines that fix the seats bug, and the officers-first ordering.
  The own-council guard fails 19 tests when flipped; the same-council parent guard fails 7.
- **Over HTTP against `tms_local`**, as the seeded clerk and as the administrator:
  - The confined clerk is offered only Mokoena in the council picker and only Mokoena's own
    serving member in the seat picker; asking for Bakoena's committees by identifier returns
    nothing. Mokoena genuinely has none, and the screen says so in words.
  - Bakoena renders Finance Committee with two serving, Audit Subcommittee indented beneath it
    reading "Subcommittee of Finance Committee" with one — and the chairperson at the top of
    the table, with the committee position and the council position side by side
    ("Chairperson / Chairperson" against "Committee Member / Ordinary Council Member").
  - Three refusals fired with their real messages and **wrote nothing** (verified by row count
    afterwards): Mokoena's member onto a Bakoena committee, a subcommittee under a
    subcommittee, and a second seat for someone already sitting.
  - The happy path end to end: a Land Allocation Committee established, a member seated as its
    chairperson *while* sitting as an ordinary member of Finance — which is the per-committee
    occupancy rule working, not a loophole — then disbanded, which closed that seat with the
    date and reason, and showed on the member's profile as "until 2026-09-30 / Disbanded".
  - That committee is reproduced in the seed with the identifier it was actually given, so a
    fresh database and the working one agree; re-running the seed left the counts unchanged.
- **The migration's own guards ran for real** against `tms_local`: four preconditions, eight
  verification checks (both tables, both filtered unique indexes confirmed as
  `is_unique = 1 AND has_filter = 1`, the name index, three foreign keys) and the drift guard.
  All passed.

### Two notes on the local database

`dotnet ef database update` **does not read user-secrets.** The design-time factory reads
`ConnectionStrings__DefaultConnection` from the environment, and with that unset it fell back to
a database called `TradCouncilDb` and migrated *that* — fourteen migrations into a database
nobody is using. `tms_local` was untouched and nothing was lost, but the run has to be made as:

    $env:ConnectionStrings__DefaultConnection = '...Database=tms_local...'
    dotnet ef database update --project ForekBase.Infrastructure --startup-project ForekBase.Web

`TradCouncilDb` now exists on the LocalDB instance, fully migrated and empty of demo data. It is
not being used and I have not dropped it; say the word if you want it gone.

The seed (`Data/Seed/local-demo-data.sql`) now also creates a third member, Dineo Letsie on
Bakoena as an ordinary member, plus a Finance Committee with an Audit Subcommittee under it,
Thabo chairing finance and Dineo sitting on both. Mokoena deliberately has no committees, which
is the other case the screen has to put into words.

## Module 03 Phase G, foundation — the role grant table could not do its job (2026-12-07)

Requirement 52 wants a membership ending to take away the grants it was given on the strength
of. Before anything could be built on `Authentication.UserRole`, the table had to be able to
answer "which grants belong to this account" reliably, and it could not. Four faults, all
pre-existing, all now fixed.

### 1. `UserId` pointed at nothing

`UserRole.UserId` holds a `UserAccount` id — the authorization path reads it that way, and so
does every screen — but the column had **no foreign key and no index**. Grants could name an
account that does not exist and nothing would notice; finding an account's grants was a table
scan. Phase G adds `FK_UserRole_UserAccount_UserId` with `NoAction` (a deliberate choice:
deleting an account should fail loudly while grants exist rather than quietly take them with
it) and a unique filtered index.

### 2. Two invented columns, one of them an FK from permissions into the survey tables

The entity carried `public User User { get; set; }` — a navigation to `Domain.Entities.User`,
a different type from `UserAccount`, with no FK property of its own. EF did what it always does
with an unmapped FK plus an inferrable navigation: it invented a shadow column. Two of them,
in fact — `UserAccountId` (from `UserAccount.UserRoles`) and `UserId1` (from the bogus `User`
navigation), each with its own index and its own foreign key. Every row ever written left both
null, so `FK_UserRole_User_UserId1` was a live foreign key from the permission tables into the
survey tables that had never been exercised. The navigation is gone, both columns and both
indexes are dropped, and `UserId` now carries a remark saying what it is so the next person
does not add the navigation back.

*The same fault still exists on `Opportunity.ProjectId1`.* Not touched here; recorded so it is
not forgotten.

### 3. Every grant-and-revoke cycle left a row behind

`ReplaceUserRolesAsync` compared the request against the **active** grants only. A role that had
been granted and later revoked looked absent, so it was inserted again, and the revoked row
stayed. Unbounded: nothing stopped it. The screens never showed it because the read path runs
`Distinct()` over the roles. The method now revives the most recently revoked grant for that
role instead of inserting, and `IX_UserRole_User_Role_Active` — unique on `(UserId, RoleId)`
filtered to `[IsActive] = 1` — means the database refuses a second live grant even if some
future code path forgets.

The filter matters: without it the index would forbid ever revoking and re-granting, because
the revoked row would still occupy the pair. The history is kept; only one of them may be live.

### 4. The cache invalidation was commented out — and that is the "needs a restart" symptom

`_permissionCache.Invalidate()` was commented out in `ReplaceUserRolesAsync`. There was nothing
in the class to call it on, so it had been commented rather than wired. `RoleService` calls it
in three places for changes of exactly the same kind. The cache keys a user's grants on a
generation counter that only that call bumps, behind a sixty-second expiry — so a role granted
or revoked here took up to a minute to mean anything. **This, not anything in the
authentication cookie, is why granting a role appeared to need a restart.** The cache is now
injected and invalidated. This corrects my own earlier, incomplete explanation of that symptom.

### Verification

- **513 tests, 0 failures**, with the web app stopped. Eleven of them are new, in
  `ForekBase.Tests/Permissions/UserRoleGrantTests.cs`, and three of those assert that the
  *database* refuses what the service refuses: a grant to an account that does not exist, a
  grant with no account, and a second live grant of one role. Two more prove the revive path by
  row count — ten grant/revoke cycles leave one row — and two prove the cache is invalidated on
  success and left alone on a refusal (the harness's `CountingPermissionCache` counts, and
  throws from `AuthorizeAsync` rather than stubbing it silently).
- **Six mutations, all caught**, one after a real test gap was closed. Changing
  `OrderByDescending(e => e.ModifiedOn)` to `OrderBy` survived the first run: the tests revived
  *a* revoked grant without caring which. `Reviving_takes_the_most_recently_revoked_grant`
  writes two revoked rows dated 2024 and 2026 and names the one that must come back; the
  mutation now fails. The one survivor I let stand is `.IsRequired()` on the foreign key —
  `UserId` is a non-nullable `Guid`, so EF infers requiredness from the CLR type and removing
  the call changes no schema. It stays as self-documentation.
- **Over HTTP against `tms_local`**, two browser sessions at once, the administrator and the
  seeded clerk:
  - The clerk reaches `/CouncilMembers/Index` (200). The administrator revokes the clerk's only
    role. The clerk's **very next request** is 403 "Access denied." — no restart, no waiting out
    the sixty seconds.
  - Granted back: 200 again on the next request, and the grant table still holds **one row** for
    that clerk, the same row revived.
  - Five further grant/revoke cycles through the real screen: still one row, live, 200.
  - The clerk is left holding SuperAdmin exactly as the seed has it, so nothing in the demo data
    needs recreating.
- **The migration's own guards ran for real**: seven preconditions (both tables present, no FK
  yet, no orphan grants, no duplicate live grants, both shadow columns empty) and six
  verification checks — the FK present and enabled, the index unique *and* filtered, both shadow
  columns gone, and `dbo.User` and the `SurveyResponse` table still present. That last pair is
  there because EF first scaffolded this migration as *dropping those two tables*: they were
  reachable in the model only through the bogus navigation, and removing it made them
  unreachable. `modelBuilder.Entity<SurveyResponse>()` now names them explicitly so they stay
  mapped on their own account, and the migration refuses to pass if they ever go.

## Module 03 Phase G — a member's login, what it may do, and what the seat loses (requirements 29, 30, 31, 32, 52, 2026-12-07)

The foundation above made the grant table able to answer "whose grant is this". This is what
was built on it.

### What was missing

Memberships lived in `MasterData.CouncilMembers` and logins in `Authentication.UserAccount`,
and **nothing joined them.** So the system could not say whether a member had access;
requirement 30 could not grant a role *to a member* because there was no account to grant it
on; and requirement 52 was unanswerable in principle, because no grant recorded that it had
come from a seat — the only choices were to take everything away from an account or to leave a
departed member with the access their seat had given them.

### The three columns, and why they are where they are

`CouncilMembers.UserAccountId` — the link, on the membership rather than on the account. The
membership is already the join record: it points at the resident, the chief, the headman, the
village, the ward, the office. A person may hold memberships over time, and a new appointment
is a new membership record, so putting the link on the account would mean one account could
only ever belong to one appointment. `IX_CouncilMembers_UserAccount_Active` is unique and
filtered on `IsActive`, so an account serves at most one *current* membership and somebody
re-appointed keeps the account they had — the same shape the identification number and position
indexes already have.

`UserRole.TraditionalCouncilMemberId` — the provenance. Null is the ordinary case and
deliberately so: an administrator's grants are the account's and survive every membership
change. Mapped as a foreign key with **no navigation property**, because a navigation on that
class is exactly what produced the two shadow columns the foundation had to drop.

`UserRole.WithdrawnWithMembership` — the difference between "the suspension took this away" and
"somebody decided to take this away". Without it, reinstatement would also restore roles an
administrator had deliberately removed. `CK_UserRole_WithdrawnWithMembership` holds it to a
revoked, membership-earned grant, so a meaningless flag cannot sit on a live row waiting to
mean something.

### Decisions worth recording

- **An unconfined account is refused, not confined.** Phase H's `UserAccount.TraditionalCouncilId`
  is what confines an account to one council, and a member's account must be confined to the
  membership's council. The obvious move is to set it while linking. That is refused: confining
  an account is the one act that decides what a person can see and write, it belongs on the
  screen that does it with its own audit line, and an administrator's unconfined account linked
  to a seat would otherwise be silently cut off from every other council. The refusal says where
  to go instead.
- **Registration was dropping the council on the floor.** `UserAccountViewModel` has carried
  `TraditionalCouncilId` since Phase H and the Register screen offers it, but `RegisterAsync`
  never copied it onto the entity — so every account was created *unconfined* whatever the form
  said, and had to be confined afterwards through a different screen. An account meant to belong
  to one council and silently created able to read all of them is the Phase H guarantee leaking.
  Fixed where the account is made, which is also what lets requirement 29 create a confined
  account in one save rather than three.
- **Two screens, two sets of grants.** The account's own screen (`ReplaceUserRolesAsync`) owns
  the grants with no membership behind them; the member's access panel owns the grants a seat
  earned. Each leaves the other's alone. The account screen lists every role the person holds,
  so a seat's role shows as ticked there — unticking it does nothing, and the screen **says so**
  rather than appearing to obey and not obeying. The alternative, letting that screen revoke a
  seat's grant, would destroy the record that makes a lifted suspension able to give it back.
- **Requirement 31 kept deliberately rather than by absence.** It was Done before because
  nothing granted anything at all. Building 29 and 30 is exactly where that could quietly stop
  being true, so creating an account grants nothing, linking grants nothing, and no position,
  standing or committee seat implies a permission anywhere. Three tests assert it.
- **A role held outright is not granted again through the seat.** The filtered unique index
  allows one live grant of a role per account, and a duplicate would make a membership ending
  look as though it had taken away access that was never the seat's. Reported rather than
  silently skipped.
- **The withdrawal runs inside the membership service's own save**, beside `ReleasePositionsAsync`
  and `ReleaseCommitteeSeatsAsync`, for the reason recorded in Phase F: a call out to the
  permissions service would save separately, and a failure between the two saves would leave a
  removed member still able to act for the council — the exact state the requirement exists to
  prevent. Setting a member's roles, which has no such atomicity requirement, *does* go through
  the permissions service, because that service owns that table.
- **A suspension is not an ending.** Requirement 52 names both and they behave differently: an
  ending is final, a suspension is current and reversible (requirement 48 reinstates into the
  same seat). A suspension therefore withdraws the seat's permissions and leaves the seat
  intact, and reinstatement gives back what the suspension took — skipping any role the account
  has acquired in the meantime, because restoring it would fail the whole reinstatement over an
  access the person already has.
- **The password is set by whoever creates the account.** `RequestPasswordResetAsync` stores a
  reset code and the dispatch of it is still a TODO, so an account created with a password
  nobody can deliver is an account nobody can use. The honest flow today is that the clerk sets
  a first password — validated by the existing strength rules — and the member changes it. The
  password is never logged, never put in TempData or a query string, and never written to the
  seed.

### Out of scope, and said so

Requirement 33, approval authority, belongs with Module 05's plot approval chain (requirements
39–44), not here. Requirement 48's "where authorised" is still Partial: Phase G built the
grants, but reinstating a member is gated only by the controller-and-action check that covers
the whole screen, so *who* may reinstate is a matter of how the role table happens to be
configured. Naming that act as a permission of its own is small, separate work.

### Verification

- **543 tests, 0 failures**, with the web app stopped. Thirty are new, in
  `ForekBase.Tests/CouncilMembers/CouncilMemberAccessTests.cs`, and two of them assert that the
  *database* refuses what the service refuses: one account serving two current memberships, and
  the withdrawal flag on a live grant.
- **Twelve deliberate mutations, every one caught**, run one at a time: the unconfined-account
  guard, the other-council guard, the already-serving guard, a suspension counted as carrying
  access, the account screen stripping a seat's grants, a role held outright granted twice, a
  suspension that does not withdraw, a withdrawal that leaves the cache alone, a reinstatement
  that ignores the withdrawal flag, a reinstatement that restores over a live grant, the
  membership-account index made non-unique, and the check constraint made vacuous.
- **Over HTTP against `tms_local`**, as the administrator and as the confined clerk:
  - **Requirement 29.** An account created for Dineo Letsie from her profile: confined to
    Bakoena, and holding **no grants at all**.
  - **Requirement 31.** That zero is checked by row count rather than read off the screen.
  - **Requirement 30 and 52 end to end.** The clerk's account was linked to Palesa Radebe's
    seat, its own SuperAdmin grant revoked from the account screen and re-granted through the
    membership. The clerk, signed in in a second session, reached the register (200). Palesa was
    then suspended: her seat's grant went inactive with `WithdrawnWithMembership = 1`, and the
    clerk's **very next request** was 403 — no restart, no waiting out the sixty-second cache.
    Reinstated: the grant came back, the flag cleared, and the next request was 200.
  - **Five refusals fired with their real messages and wrote nothing** (confirmed by row count
    afterwards): the unconfined administrator account onto a seat — and the account was left
    unconfined, not quietly confined; Mokoena's clerk onto a Bakoena seat; roles for a member
    with no account; a second account for a member who has one; and a role already held on the
    account, which reported "1 role was already held on the account in its own right, so it was
    not granted again through the membership" and inserted nothing.
  - The *already-serving-another-member* refusal could not be reached over HTTP: the council
    check fires first, and the demo data has only one member on Mokoena. It is covered by two
    tests instead, one on the service and one on the index.
  - Everything is reproduced in `Data/Seed/local-demo-data.sql` with the identifiers the
    application actually gave, and re-running the seed left every count unchanged. The three
    states the panel has to render are all present: Thabo with no account, Dineo with a role
    held on her account, Palesa with a role held through her seat.
- **The migration's guards ran for real**: five preconditions and seven verification checks,
  including that Phase G's own foreign key and filtered unique index are still standing and that
  neither shadow column has come back. All passed.

### Two things found along the way

- **There is no role-management screen anywhere.** `RoleService` and `RolePermission` exist and
  nothing in the web project reaches them, so SuperAdmin — created by the bootstrap seeder — is
  the only role in the system. Requirement 30 is about granting roles to a member, not about
  authoring roles, so this is not a gap in Phase G; but it does mean the only grant anyone can
  make today is the whole of the system, and the seed note now says so.
- **An account created for a member on this database is inactive.** The tenant has no product
  key, so `RegisterAsync` validated the licence, found none, and created the account inactive
  with an advisory. That is correct — a member's login is a licensed seat like any other — and
  it is recorded in the seed rather than tidied away, because a reader finding an inactive
  account there would otherwise assume a mistake.

---

## Module 03 Phase H, second pass — the places, and the people in them (2026-12-07)

The first pass confined a user to their own council across Module 03: a council conjunct ANDed
onto the global query filter, and a save-time refusal for the writes a filter cannot see. It
covered the council, its membership, its leadership and its committees, and it deliberately
stopped there — the villages and the people living in them were left for a pass that could say
what changing them meant, because Modules 01, 02 and 04 all read them.

This is that pass. It adds four entity types, and the fourth one is the reason the pass matters
more than a line in a dictionary.

### The four, and why each one is a different problem

- **`Village`** already had a real `TraditionalCouncilId`. Opting it in was a one-line change and
  the easiest thing here.
- **`VillageSection`** and **`CommunityMember`** reach their council through a **required**
  `VillageId`. A query filter that reached through that navigation would make EF inner-join to
  `Village`, and the scoping would then be a property of the join's shape rather than of the
  data — the trap this project has now hit three times. So both carry a **denormalised**
  `TraditionalCouncilId`, stamped from the village by `StampCouncilFromOwner` and settable by
  nobody: no form, no view model and no service mentions it.
- **`TraditionalCouncilMunicipalWard`** was the find. `CouncillorService` derives which
  councillors a council may see from the municipal wards that council has declared, and says so
  in a comment: *"A council that has declared no municipal wards sees no councillors."* That was
  not true. The query it derived the list from filtered on `IsActive` and nothing else, so it
  read **every declaration in the tenant** — a council that had declared nothing saw every
  councillor, and a council that had declared ward 1 saw ward 2's councillor as well. The comment
  described the intended rule; nothing implemented it. Opting the declarations in is what made
  the code's own claim become true.

### `CommunityMembersService` mentioned no council anywhere

The residents' register was the real leak. Nothing in that service had any notion of a council,
so a clerk confined to one council was shown every resident the installation held, with their
identification numbers — requirement 73. The filter closes the reads. Two things had to be fixed
for the writes:

- **Nothing checked that the village existed at all.** A posted village id that was stale,
  forged, or another council's reached `SaveChanges` and came back through the catch as *"An
  unexpected error occurred"* — which is what Phase H's own test condemns as a refusal. Both
  the registration and the move-between-villages path now refuse with one message that names
  neither the village nor its council, because saying which of the two failures it was would
  confirm the village exists and say whose it is.
- **A move is how a resident's council changes.** The stamp re-derives the council when the
  village is modified, so moving somebody into a village you cannot see would move them out of
  your own council. Refused before anything on the record is touched.

### A guard deleted rather than fixed

Phase D gave the resident picker an explicit by-name refusal: *"X does not live in a village
under your traditional council."* With the filter on `CommunityMember` that guard is
unreachable — the row is not there to be named — so it was deleted and the test that pinned its
message now pins the not-found refusal instead. "Not found" is also the better answer: naming
the person and the council they live under is precisely the disclosure being prevented. A guard
that cannot fire reads like the thing doing the work, which is worse than no guard at all.

### Two corrections to this document's own record

- **Requirements 92 and 99 (Module 01) and 48 and 49 (Module 02) were marked Done citing tenant
  isolation.** That was wrong, and the requirement docs now say so: a tenant is a licensing
  boundary holding several councils, so tenant isolation separated customers and said nothing
  about one council reading another's rows. `Plot` has a required `VillageId` and is not scoped,
  so an official still sees every plot in the tenant. That is Module 01's own slice — plots carry
  occupants, transactions and history, and each needs the same treatment or the scoping has a
  hole.
- **Requirement 94 (Module 02)** said tenant isolation already prevented a chief reading another
  council's records. Same correction. `Chief` and `Headman` are still unscoped, and for a reason
  worth keeping: a council points at its chief rather than the other way round, so there is no
  column on the row for a filter to read.

### What the mutations said, including the one that was right to survive

- **A mutation that removed `Village` from the scoped list survived the first run**, and it was a
  real test gap rather than an equivalent mutant. `GetAllVillagesAsync` and `GetVillageAsync`
  both include `TraditionalCouncil`, a *required* navigation, so EF inner-joined to a table that
  was already filtered and the village vanished with it. Village scoping held without the column
  being read at all — the inner-join trap wearing the other hat, and it would have stopped
  holding the day somebody removed an include. The test now reads `Context.Villages` with
  nothing included, and the mutation is caught.
- **A mutation that removed `VillageSection` from the scoped list was caught 42 times over**, but
  for the wrong reason: dropping it from one dictionary and not the other trips the drift
  tripwire in the stamp, so every section write throws. The coherent mutation — out of **both**
  dictionaries at once — was run by hand, and failed 5 tests on the filter itself.
- **One survivor is deliberate.** The drift tripwire — the throw when a village-derived type is
  not also council-scoped — cannot fire while the two dictionaries agree, so no test can catch
  its removal. It exists for the edit somebody makes next year, and it is kept as what it is: a
  tripwire, not behaviour.

### Verification

- **558 tests, 0 failures**, with the web app stopped. Fifteen are new and one was rewritten:
  village, section, resident and ward-declaration scoping; the stamp, including a village
  created in the same `SaveChanges` and a resident who moves between councils; the refusal when
  a village cannot be found; and two in `CouncillorWardTests` for the rule Module 04 only now
  obeys.
- **Twelve mutations, every one caught**, run one at a time — after two of them were not, and
  both survivors were worth the trouble: one exposed the inner-join reliance described above,
  the other is the deliberate tripwire.
- **Over HTTP against `tms_local`**, as the administrator and as the clerk confined to Mokoena:
  - **Villages.** The administrator's register lists all four (Mahlakeng, Makeneng, Tshepiso,
    Tshiame); the clerk's lists Makeneng alone. One of Bakoena's villages opened by its own
    identifier: 200 for the administrator, *"could not be found"* for the clerk.
  - **Residents.** The administrator sees the register; the clerk sees only Mokoena's resident.
    This is requirement 73's leak, closed and shown closed.
  - **The refusal fired with its real message and wrote nothing** — the clerk posting a resident
    into one of Bakoena's villages got *"That village could not be found. Choose a village of
    your own traditional council."*, and the row count for that identification number afterwards
    was 0.
  - **Ordinary work still works.** The clerk registered a resident in their own village, and the
    council on the row came back as Mokoena's, stamped from the village by the save — nothing in
    the form, the view model or the service mentions a council.
  - **Councillors.** Both councils declare ward 7, which is requirement 19's arrangement and
    makes a councillor visible to both, so that could not show the confinement. Bakoena alone
    then declared ward 12 and a councillor was registered holding it: the administrator sees
    Sipho Khumalo, the clerk does not. Before this pass, every council saw every councillor.
- **The migration's guards ran for real** against `tms_local`: eight preconditions and six
  verification checks. The backfill was read back two ways — nothing left on an empty council,
  and nothing disagreeing with its village. 4 residents and 2 sections at the time; both indexes
  present.
- **Everything is reproduced in `Data/Seed/local-demo-data.sql`**, which now creates a section and
  a resident in each council and the one-council ward declaration, and reports four new counts
  including *residents on an empty council* and *rows whose council disagrees with their
  village*. Run twice: every count unchanged. The seed takes the council from the village by
  join rather than writing a literal, because raw SQL goes round the stamp and a second opinion
  about a derived column is how they drift.

### A note on the test run, and 78 abandoned databases

The first full run after this work reported **15 failures** — `Could not obtain exclusive lock on
database 'model'`, login timeouts, and services reporting "an unexpected error" where the cause
was a connection that never opened. None of it was real. The xUnit harness builds a
`tms_test_<guid>` database per test, and the crashed runs had left **78** of them behind; LocalDB
was spending its connections on them. Dropping those (and nothing else — `tms_local` and the
other projects' databases were not touched) took the same suite from 15 failures in 6 minutes to
**0 failures in 2 minutes 44**.

This is the one part of "one database, not throwaways" still outstanding. It is the harness's own
scratch space rather than anybody's data, but it accumulates silently and then presents as a
dozen unrelated-looking failures, which is the worst way for an environmental problem to arrive.

## Module 04 Service providers — the people and businesses offering services (2026-12-08)

The slice after Phase H, chosen because the entity was named in that pass as something every
council could see. One sentence of specification, and one design answer to a direct question:

> these are just people/business who are offering their services registered in a village

> Village optional, no village = shared

`REQUIREMENTS-SERVICEPROVIDER.md` is the document for this entity and states plainly that no
numbered specification was received, so that nobody later reads a derived list as a given one.

### The entity had no village, no council and no owner

`ServiceProviders` was one record with four consumers — a spaza shop, an undertaker, a project
subcontractor, and an unread collection on `Project` — and nothing to say where any of them
was. Every traditional council in a tenant saw every other council's traders. It now carries
`VillageId` (nullable), `TraditionalCouncilId` (nullable, derived) and `CommunityMemberId`
(nullable).

Nullable village is the design decision, not a shortcut. A spaza shop is in a village; an
undertaker serving the district is in none, and inventing one to put them in is a false record
every council then works around. A provider with no village has no council and is admitted by
the filter for every council of the tenant — the treatment municipal wards and ward councillors
already had.

The two optional relationships are **stated** rather than inferred, because an unmapped foreign
key plus an inferrable navigation is how this model has three times grown a column nobody
asked for: `UserId1`, `Opportunity.ProjectId1`, and `ServiceProviders.ProjectId`, found in this
slice.

### `Project.ServiceProviders`, and a migration that checks before it drops

That collection navigation is read by no service and no view, and it had given the table a
shadow `ProjectId` column asserting that a provider belongs to at most one project. It does
not — `ProjectSubcontractor` is the join that says so. The navigation is now `Ignore`d and the
column dropped.

The scaffolded migration wanted to **rename** `ProjectId` to `VillageId` and rename its index
to match, which would have carried whatever project identifiers the column held into a column
claiming to name a village, and then put a foreign key to `MasterData.Villages` over the
result. Rewritten by hand as a drop and an add, guarded by a precondition that counts non-null
values and stops the deployment naming the count if there are any. Every row in `tms_local`
held `NULL`, and "I checked and it was empty" is a memory, not a precondition.

### Four defects where the screen said the work had been done

- **The edit changed nothing.** `_mapper.Map(existingServiceProvider, serviceProviderViewModel)`
  — source first, destination second — copied the stored row onto the incoming form and
  discarded every change a person had typed. Only the operational status survived, because it
  was assigned to the entity before the map. The screen reported "Service Provider Successfully
  Updated". Now the editable fields are assigned by hand; a corrected `Map(viewModel, entity)`
  was rejected because it would also write `Id`, the audit columns, `ContactDetailsId` and the
  opportunities collection from whatever the post carried.
- **The delete deleted nothing.** It called the repository's `DeleteEntityAsync`, whose
  soft-delete branch is `//entity.IsActive = false;`, commented out, followed by an `Update` of
  an unchanged row and a save. "Service Provider Successfully Deleted", and the next list showed
  it again. The same repository defect is now recorded against six services. It is a
  deactivation, and deactivation is also the right answer: a burial record points at its
  undertaker and a project at its subcontractor.
- **The status dropdown only worked because the edit was broken.** It posted `id` and `status`
  to the full edit action, which takes a whole provider, and reached the right column only
  because that action discarded the empty name, type and contact person it was sent along with
  them. Correcting the edit would have made the dropdown start blanking records. It is now
  `SetOperationalStatus`, an operation of its own, answering with status codes to the `fetch`
  that calls it rather than a redirect the caller read as success.
- **Two views did not exist.** `GetServiceProviderById` and `EditServiceProvider` both returned
  `View(model)` with no such file in the project, so both threw — and the edit POST's error
  path returned the same missing view, throwing a second time on top of the first. Both written.

### The permit

Any extension, any size, written into `wwwroot/Logos`, which `UseStaticFiles` serves to anybody
who guesses a name. An `.html` or `.svg` permit was therefore a page on the council's own
origin, where its session cookie lives. The extension came off the posted file name and was
concatenated onto the saved path.

Now: an allow-list of `.pdf .jpg .jpeg .png .heic`, a 5 MB limit, a stored name built entirely
from a new identifier plus the checked extension — nothing of the uploader's naming reaches the
path, so there is no sanitising to get wrong — and the file written to
`ForekBase.Web/Uploads/Permits`, outside the web root, which `.gitignore` now excludes so a
local verification run cannot commit somebody's trading licence. It is handed out by
`DownloadPermit`, which takes the **provider's** identifier and never the file name, so the
council filter decides what can be asked for. Verified: the static path 404s when signed in,
the download works for the clerk's own provider, and a provider with no permit on file 404s.

The register's permit link had pointed at `DownloadMedicalCert` — an action that has never
existed on this controller; the name came from the death-report screen. Every permit link on
the screen was a 404.

The upload was also **demanded of every registration** while the form called the field
"Optional" and the success message said only some providers need one. Three places disagreed
about one rule; the form and the message were right.

### Changing whether a provider is shared

A clerk may **register** a shared provider. A clerk may not **move** an existing provider
across that line, in either direction: clearing a village hands their council's trader to
everybody, and registering a shared provider in one of their villages takes the district
undertaker out of the other councils' reach. The council comparison in `RefuseCouncilEscape`
does not catch either, because one side of the change is `NULL` and `NULL` is nobody's council
— so `RefuseSharing` was added beside it.

The service refuses it first, with words a person can act on. That is **not** the control and
is not pretended to be: the control is in the context, it runs on every save of every service,
and it is tested on its own by a write that goes straight to `SaveChanges` with no service
involved. Without that second test, a mutation removing the context guard passes on the
service's message alone, and the next service to touch this table would have no guard at all.

### Mutation testing: 17 run, 15 caught, 2 survivors

Every guard this slice added, one mutation at a time.

Three survivors on the first pass. One was a real gap — the edit path's duplicate check had no
test that a *deactivated* provider releases its name, nor that renaming onto an active one is
refused, nor that saving under an unchanged name is not a duplicate of itself. Three tests
added; all three mutations now caught, one of them 5 times.

The two that remain are equivalent mutants **today**, and are kept rather than chased:

- `if (isNullable)` in place of `if (isNullable && IsSharedWhenNull(clrType))` — every nullable
  council column would be treated as shared.
- `RefuseSharing` returning for nothing instead of for types that are not shared-when-null —
  every council-scoped entity would have its sharing changes refused.

Both differ only for an entity whose council column is nullable, and `ServiceProviders` is the
only one. Neither can be killed without inventing a second such entity purely to be mutated
against, which would be a test of the test. **They become real the moment another entity gets
a nullable council**, and this paragraph is the tripwire for that edit — the same treatment as
the stamp's drift tripwire in Phase H.

### Verification

- **35 tests** in `ForekBase.Tests/Vendors/ServiceProviderTests.cs`. Full suite **593 passed,
  0 failed**, in 3m29.
- The read paths are deliberately **not** asserted through the service. They map; the AutoMapper
  profiles live in `ForekBase.Web`, which `ForekBase.Tests` does not reference; a mapping
  service returns empty from inside its own catch, so an assertion on the register would pass
  whatever the filter did. Visibility is asserted on the context, where the filter actually is.
  Same reasoning as the residents' register in Phase H, and worth stating twice.
- **Driven over HTTP** against `tms_local`, two accounts — the unconfined administrator and
  `clerk@forek.co.za`, confined to Mokoena:
  - the register: administrator **5** providers, clerk **3** — Mokoena's own plus the two
    shared ones. Neither Tshiame row appears for the clerk.
  - the registration form's village list: administrator Makeneng, Tshepiso, Tshiame; clerk
    Makeneng alone.
  - the detail and edit screens: 200 for the clerk's own provider, **404** for Bakoena's.
  - the edit saved: name, contact person and years of experience all changed in the database,
    `ModifiedBy` = `Lerato`, and the stored permit untouched. This is the reversed-map defect,
    shown fixed on the real screen.
  - registering in Bakoena's village: refused, nothing written. With an `.html` permit: refused.
    In their own village with a `.pdf`: 302, council stamped from the village, permit on disk
    outside `wwwroot`, `CreatedBy` the clerk and not `"System"`.
  - deactivation: 302 and the row kept, `IsActive` cleared and the status Suspended; 404 for
    Bakoena's provider, whose row was untouched.
- The **migration's precondition ran for real** against `tms_local` before the drop: 1 provider,
  0 holding a `ProjectId`. Afterwards `ProjectId` is gone, the three new columns are present,
  and both new indexes exist.

### The defect the tests could not have found

`SetOperationalStatus` takes the status as an enum parameter. A posted `status=9999` **fails
model binding**, so the parameter arrives as the enum's default — `Submitted` — and the
service's `Enum.IsDefined` check never sees the value that was sent. Posting a nonsense status
therefore reset the provider to Submitted and answered **200**.

The unit test calls the service directly with a cast, which does reach that check, so it passed
and would always have passed. The guard is now at the action too, on `ModelState`, and both are
kept: the action's for what the binder rejects, the service's for a caller that is not the
action. Re-driven over HTTP: `status=9999` and `status=NotAStatus` both 400 with the column
unchanged, `status=Active` 200 with the column changed.

This is the clearest case so far for driving the screens as well as running the suite. A test
that exercises a service directly cannot see a defect introduced between the request and the
service.

### Dead controls removed

- "Refresh Status" was a button with no handler anywhere in the file — nothing listened for
  `.refresh-status`. Replaced by Open, Edit and Deactivate, which is how the register now
  reaches the two new views and the deactivation at all.
- The toast said "Status updated & notification queued." on any 200. Nothing in the application
  queues a notification. It says what happened, shows the refusal when there is one, and puts
  the dropdown back to the stored value when the save was refused — it used to leave the screen
  showing a status the database had rejected until the next reload.
- The register read `p.ContactDetails?.PrimaryCellphoneNumber`, which is null whenever the
  contact row was not included, so the telephone number came and went with the read path. It
  reads the flattened field, and the detail read now includes the contact row — the detail
  screen had no number and no email at all.

### Seed

Four providers, in `Data/Seed/local-demo-data.sql`: Tshiame Hardware (Bakoena), Makeneng Spaza
(Mokoena, owned by Lindiwe Sithole — the link rather than a second copy of her), Maluti
Undertakers (no village, shared with every council) and Tshiame Panelbeaters (deactivated, so
the register has a closed row and the name-release rule has something to show). Three new
counts, and *rows whose council disagrees with their village* now covers providers too: **0**.

The council is taken from the village **by join** and never written as a literal, because raw
SQL goes round the stamp and a second opinion about a derived column is how they drift.

`tms_local` was put back to exactly what the seed describes after the HTTP run: the two rows the
verification edited were restored and the one-off row it registered was removed, so the seed
script remains an accurate record of what is in the local database rather than an approximate
one.

### Not closed, and not pretended otherwise

- **Permit expiry.** There is no expiry date on the entity. A permit nobody can be asked to
  renew is half a control. Needs a column, a migration, a place on the screens, and somebody to
  say what happens when one lapses.
- **`TradingService.MapToEntity`** assigns the `ServiceProvider`, `CommunityMember` and `Ward`
  navigations straight from a posted view model — the same mass-assignment shape already
  recorded against `CreateDeathReportEntity`. It touches this entity. **Not fixed here**, and
  it is the first thing to do to the trading screens.
- **A shared provider is editable by any council's clerk.** That follows from being shared, and
  is the same as municipal wards and ward councillors today. Whether editing should be
  administrator-only, as sharing now is, needs a specification.
- **Per-screen role grants** for this register. Authenticated and council-scoped; there is still
  no role-management screen anywhere in the application.
- **Rows with a permit under `wwwroot/Logos`.** `DownloadPermit` will not serve them, by design:
  it looks only in the permit folder. A deliberate 404 rather than a path reaching back into a
  served directory. Nothing in `tms_local` has one.

## Module 05 Cultural life — ceremonies, initiation schools, initiates (2026-12-09)

Three registers in one slice, because they cannot be separated: an initiate is placed at a
school, and the question of whose council an initiate belongs to only has an answer once you
know what a school's council is. Driven by two decisions — a cultural event's village is
required, and the age rule is a floor of 16 with parental consent needed below 18 — and by
section 25 of the Customary Initiation Act 2 of 2021, which is where the second comes from.

`REQUIREMENTS-CULTURALLIFE.md` is the full reading: 29 derived requirements, what each entity
was before, and the gaps stated rather than left to be found. What follows is what this slice
did to the code.

### The council derivation stopped being about villages

`CouncilModelConfiguration.VillageDerived` was a map of entity type to the name of its village
foreign key. An initiate has no village: he has a resident, and his record has to follow the
resident, because a young man may be initiated at a school across a council boundary and a
death has to reach the council he comes from, not the one that ran the school.

So the map became `CouncilDerived`, entity type to `CouncilSource(string ForeignKey, Type
Owner)`, and `StampCouncilFromVillage` became `StampCouncilFromOwner`. Two owners are in use —
`Village` and `CommunityMember` — and the owner is **named** in the configuration rather than
assumed. `CouncilOfOwner` throws for an owner it has no branch for, so the next entity cannot
quietly derive a council from a row that has none; `CouncilOf<TOwner>` then reads the owner's
own council column, preferring an owner already tracked so that an owner and a row following it
in one `SaveChanges` work, and falling back to a read with **both filters suppressed** —
suppression is right there and nowhere else in a request, because this is deriving a fact about
a row and not deciding what somebody may see.

Two traps on the way:

- `IEntity` is ambiguous. `ForekBase.Domain.Entities.Common.IEntity` and
  `ForekBase.Application.Common.Interfaces.IEntity` both exist, and the unqualified name bound
  to the wrong one — `CS0311`, `Village` cannot be used as `TOwner`. The constraint is now
  spelled out in full.
- `Domain.Entities.Common.IEntity` declares the audit columns and **not `Id`**, so generic code
  cannot say `o.Id`. The key is read as the literal `"Id"` through `entry.Property` and
  `EF.Property<Guid>`.

The refusal messages read "Cannot write a InitiationSchool" until a test asserted on one. Half
the council-scoped entity names begin with a vowel, so `ArticleFor` now picks the article; the
entity name itself is never respelled, because it has to stay greppable against the code.

### What was actually wrong

The full table is in `REQUIREMENTS-CULTURALLIFE.md`. The three that matter most:

**An arbitrary file read.** `InitiationSchoolController.FileDownload(string filePath)` took a
path from the query string and handed it to `File()`. Any authenticated user could ask for any
file the worker process could read. It is deleted — not sanitised. Permits and certificates are
now asked for by identifier, the stored name is read through a council-scoped service method,
and `ServeStoredFile` refuses a name containing a directory separator or an off-list extension
before `PhysicalFile` sees it.

**Health data served without authentication.** Medical examination certificates were written
under `wwwroot`, which `UseStaticFiles` hands to anybody who guesses a name. They are now under
`Uploads/MedicalExaminations` at the content root. Checked over HTTP: the folder answers a 302
to the sign-in page, not a file, and an unauthenticated request for the action is redirected.

**A school could approve itself.** The registration form posted `Status`, `DateApproved`,
`DateRegistered` and `ContactId` through a two-way AutoMapper profile straight onto the stored
row, and there was no approval action anywhere — the form *was* the approval. All four are the
service's now, and `SetSchoolStatusAsync` is the approval: it refuses a school holding no
permit, refuses a rejection or suspension with no reason, writes the approval date there and
only there, and clears it when the school moves off Approved.

Beside those: the reversed `_mapper.Map(entity, viewModel)` in both the event and the initiate
edit (the same shape as the service provider's, and the reason
`EventPartialViewModel`/`CircumcisionPartialViewModel` existed at all — the service destroyed
the first view model, so the same form fields were bound a second time into a partial; both are
deleted, no view referenced them); three deletes that all called the repository's commented-out
soft delete and reported success; an age rule that refused everybody under 18 and so made
`IsParentalConsentGranted` unreadable; nothing at all checking the school an initiate was placed
at; duplicate checks on `Name` across the whole register regardless of `IsActive` or council;
`ValidateEventDates` handed `EndDate.Value` from outside the try block, so a one-day ceremony
threw `InvalidOperationException` out of the service; a permit document row created whether or
not a file had been uploaded; the schools register counting approved, pending and refused by
comparing a `string` to an enum, so all three chips read zero on every load; and `eEventStatus`
having no member for an event that had taken place, while `CulturalEvent`'s own summary had
always offered one. `Completed` is appended last, because these are stored as ordinals and
inserting it in its natural position would renumber every event already on a register.

`CircumcisionInitiate → CommunityMember` was `Cascade`: deleting a resident would have taken
the record of his initiation, fatality included, with him. All five relationships of the three
entities are `Restrict`.

### The migration

`20261208183842_CulturalLifeCouncilScoping`, rewritten by hand from the scaffold. The scaffold
added the three `TraditionalCouncilId` columns with `Guid.Empty` defaults and **no backfill**,
and altered `Events.CulturalEvents.VillageId` to NOT NULL with a `Guid.Empty` default — which
on a populated database would have produced rows belonging to a council that does not exist.

What runs instead: preconditions (`THROW 50220`–`50229`: the tables exist, `Members` has a
council column, the three new columns do not yet, no event has a NULL village, no orphaned
village or member references), then the five foreign keys dropped, two indexes renamed, the
village column made NOT NULL, the three columns added, the backfill by join from
`MasterData.Villages` and `MasterData.Members`, the three `(TenantId, TraditionalCouncilId)`
indexes, two verifications (`THROW 50230`–`50235`: nothing left on `Guid.Empty`, nothing
disagreeing with its source row), and the five foreign keys re-added as `Restrict`.

Applied to `tms_local`; all four tables were empty beforehand, and that check is itself a
precondition rather than something I did once and remembered.

A note for the next one: a shadow property cannot be indexed before it exists. The three
council indexes have to be declared **after** `ApplyTenantIsolation` runs, or `HasIndex` on
the shadow `TenantId` fails the model build.

### Tests

124, in `ForekBase.Tests/CulturalLife/`: `CulturalEventTests` 36, `InitiationSchoolTests` 44,
`CircumcisionInitiateTests` 44. The suite is **717**, 0 failing.

Read paths are deliberately **not** asserted through the services. They map, the AutoMapper
profiles live in `ForekBase.Web`, and `ForekBase.Tests` does not reference it — so a mapping
read returns empty from inside its own catch and an assertion on the register would pass
whatever the filter did. Visibility is asserted on the context, where the query filter actually
is, and the registers themselves are checked over HTTP.

### Three defects the unit tests could not have found

All three came out of driving the screens, and all three sit between the request and the
service — which is where a test that calls a service directly cannot look. This is the third
slice in a row where the HTTP run found something the suite could not, and the pattern is now
clear enough to state as a rule: **a guard at the service is not verified until something has
posted at the action.**

**1. An implicit `[Required]` made approving a school impossible.**

```csharp
public async Task<IActionResult> SetSchoolStatus(
    Guid id, eInitiationStatus status, string adminRemarks, CancellationToken ct)
```

`ForekBase.Web` has `<Nullable>enable</Nullable>`, so MVC puts an implicit `[Required]` on a
non-nullable string parameter. `ModelState` was therefore invalid whenever no remarks were
posted, and the action answered its own ModelState message — "That is not an approval status."
— before the service was called at all. An approval needs no remarks, so **every approval was
refused**, and the message named the wrong field. `SetInitiateOutcome(… string fatalityDetail …)`
had it identically: every outcome but a fatality was refused, those being exactly the ones with
nothing to describe.

Both parameters are `string?` now. Whether text is required depends on which decision is being
recorded, and that is the service's to decide, which is where the rule is.

The three view models were checked for the same shape and do **not** have it: `ForekBase.Domain`
has no `<Nullable>` property, so its non-nullable strings get no implicit `[Required]`. Proved
rather than assumed — a school was registered over HTTP with an empty practice number and empty
remarks and both stored as NULL.

**2. An already-approved school was re-dated on a second approval.**

`DateApproved` was assigned unconditionally whenever the status was Approved, so pressing
approve again on a school approved last month moved the date it may operate from to today —
which is the date a municipality asked to confirm a permit reads. Found by approving a school
the seed had already approved. A school already approved now keeps its date; one approved again
after a suspension is dated afresh, because the day it may operate from really has moved.
Remarks can still be corrected either way. Two tests added.

**3. The event form's village list was empty, so no event could be registered.**

The village select is filled by `Village/GetVillagesByHeadsman` once an organiser is picked, and
that reads the villages the headsman holds jurisdiction over. The seeded headsmen held none, and
the village is now **required**, so the form could not be completed at all. A seed gap rather
than a code defect — but it made the screen unusable, and nothing in the suite could have said
so. Three jurisdictions seeded. The endpoint itself was already right: it reads
`_context.Village`, which is council-filtered, so a Mokoena clerk picking Bakoena's headsman is
offered an empty list and the administrator sees both.

### Driven over HTTP

Against the persistent `tms_local`, with the unconfined administrator and the clerk confined to
Mokoena. All five screens render. What the two accounts see, in all three registers:

| | Administrator | Mokoena clerk |
| --- | --- | --- |
| Events | all five | Umhlanga 2027 and the withdrawn clan meeting |
| Schools | all four | Makeneng only |
| Initiates | all four | Katleho only |

The writes, in both directions:

- The clerk registered an event in Makeneng: council stamped Mokoena **from the village**,
  status Scheduled whatever was posted, `CreatedBy` "Lerato" rather than "System".
- The same clerk posting a Bakoena village: refused, and nothing written.
- `SetEventStatus` with `status=banana` → 400 "That is not an event status."; `status=99` → 400;
  `status=5` (the `Completed` member this slice added) → 200; another council's event → 400
  "could not be found". This is the defect class the service provider slice found, closed here
  before it could happen.
- The event edit: ten fields changed in one post and all ten written, with a posted
  `Status=2` **ignored** — the reversed-mapper defect and the status-off-the-edit-form defect,
  both demonstrated closed on one request.
- A school approved with a permit → 200 and dated; the same approval on a school with none →
  400 naming the permit; a rejection with no reason → 400; with a reason → 200, Rejected,
  remarks stored, `DateApproved` null.
- A school still holding an open initiate → refused, record still active.
- A fatality with nothing said about it → 400; an unreadable outcome → 400; Successful with
  nothing to describe → 200. Withdrawing the record of a fatality → refused, row untouched.
- A permit uploaded through the form landed at
  `Uploads/InitiationPermits/56887e60…4c4d.pdf` — outside `wwwroot`, the name built entirely
  from a new identifier — and came back through `DownloadPermit?id=…` as 69 bytes of
  `application/pdf`. The same permit, the same file: **200** for the unconfined administrator,
  **404** for the clerk of another council. The council filter is what answers.
- A medical certificate likewise, to `Uploads/MedicalExaminations`, retrieved by its own
  council's clerk and 404 for the other's. `/Uploads/MedicalExaminations/<name>` answers 302 to
  the sign-in page, not the file.
- `DownloadPermit?id=../../appsettings.json` cannot even bind. The parameter is a `Guid`.

### Seed

`Data/Seed/local-demo-data.sql` grew a Module 05 section: two chiefs, two headsmen and their
three village jurisdictions; five events across both councils (one completed and in the past,
one with no end date, one withdrawn); four schools covering all four states — approved with a
permit, pending with none so it is neither approvable nor offered for placement, approved in the
other council, and withdrawn; and four initiates — one of 18, one of 16 with consent recorded,
one closed successfully, and one fatality. Four men of initiation age were added to the existing
residents block, which grew `Gender` and `DateOfBirth` columns so that the ages the rule turns
on are facts of the seed rather than constants in an insert. Thandi and Lindiwe keep what they
had.

Every council is taken **by join** from the village or the resident and never written as a
literal, because raw SQL goes round the stamp and a second opinion about a derived column is how
they drift. The summary gained eight counts and a second disagreement check — *initiates whose
council disagrees with their resident* — and both disagreement lines read **0**. Run twice: the
counts are identical, so it is idempotent.

Two things it cannot do. The permit file names it writes name files that are **not in the
repository**, because a stored name points into `Uploads/InitiationPermits` and no permit
document of anybody's belongs in version control; those three links 404 until a real permit is
uploaded, and one was, during verification. And the medical certificate paths are left NULL for
the same reason, more sharply: a health record of a named young man does not go in a repository.

`tms_local` afterwards: the three seeded rows the verification moved were put back to their
seeded values, so the script remains an accurate description of the rows it creates. The rows the
run itself registered — the Letsema event, the Namahadi and Qwaqwa schools with their real
uploaded permits, and Lindiwe's withdrawn registration — are left in place as additional demo
data rather than deleted.

### Not closed, and not pretended otherwise

- **Nothing checks that an initiate is male.** A female resident can be registered as a
  circumcision initiate today. It is one guard and one test, and it is left out deliberately:
  the register also has to serve `Umhlanga`, and nothing has said whether a girls' initiation
  uses this register or another. It should be decided, not inferred.
- **Who may approve a school.** The approval is a separate operation, requires a permit and
  requires a reason — but any authenticated user of the council can perform it. Same hole as the
  previous four modules: there is no screen anywhere for granting roles.
- **No initiation season.** An initiate's dates are checked against each other and nothing else
  — not against his school's operating period, and not against a council season, because no
  council season exists. The Act works in declared seasons.
- **Cross-council placement is refused rather than supported.** `FindSchoolAsync` reads the
  school through the council filter, so a council can only place an initiate at a school it can
  see, and the refusal says so rather than pretending the school is not there. Making it work
  needs a rule about which councils may see each other's approved schools.
- **A headsman is offered to every council.** `Headsman` carries no council, so the organiser
  dropdown lists both councils' headsmen. Cosmetic — the village list is scoped, so a clerk
  picking the other council's headsman is offered no village — but a confined clerk should not
  be reading another council's officials out of a dropdown.
- **No permit expiry**, on this entity or on the service provider. A permit nobody can be asked
  to renew is half a control.
- **No report or return of any kind.** The Act requires reporting to the municipality and the
  provincial house; nothing in the application produces one.
- **`TradingService.MapToEntity`** still assigns navigations straight from a posted view model.
  Untouched by this slice, as it was by the last.

## Module 05a The ceremonies a council holds (2026-12-09)

Asked after Module 05 was built and before it was signed off: are ceremonies other than
circumcision catered for? The events register was always generic, but the **list** of ceremony
types was an enum of sixteen members, and an enum is not a list a council can hold.

`REQUIREMENTS-CULTURALLIFE.md` has the addendum with the reasoning and rules 30–37. What follows
is what changed and how it was checked.

### Three things were wrong with the enum

It could not be changed without a deployment, and could not be reordered at all because the
stored events held its ordinals. It mixed categories — a public holiday
(`BasothoMoshoeshoeDay`), a dance style (`XigubuXibelani`), a catch-all for two peoples
(`SanKhoiTraditionalCeremonies`) and Eswatini's first-fruits duplicating the Zulu one. And it
was missing most of a life: no Umgidi — the welcome home after initiation, which the register
next door exists for — no Intonjane, Imbeleko, Ukubuyisa, lobola, rainmaking or communal work
party.

That last one was found by accident. During Module 05's own HTTP verification I registered an
event called "Letsema 2027", and the only type that fitted the Basotho work party was `Other`.
The backfill in this slice's migration then mapped it to Clan Meeting, which is what I had
corrected it to on the screen — the whole episode is visible in the local database.

### What replaced it

`Events.CulturalCeremonyType`, built on the shape Module 03 established for `CouncilPosition`:
an entity, `CulturalCeremonyRules.SeededCeremonies` as the one list the migration, the startup
seeder and the service all read, and the screen that maintains it. The 23 seeded rows are the
original 16 — every one kept, so no stored event lost its meaning — plus the seven the enum
never had.

Shared-when-null, like a service provider with no village: the standard list is every council's,
a council's own addition is that council's, and both go through the same query filter and the
same `SharedWhenNull` entry. `eCulturalCeremonyType` stays in the code as the identity of those
16 rows and as what `LegacyOrdinal` records, with a remark saying not to add members.

### The hole the HTTP run found

The unit tests were green, 179 of them, and the Mokoena clerk then retired a **shared** ceremony
from their own screen — which took it out of every other council's event form. Renaming one
would have renamed it for all of them. The delete path had a guard against this; the retire and
rename paths did not, and worse, the delete path's own refusal told the clerk *"Retire it to take
it out of your own list"* — advice that would have done exactly the damage the guard existed to
prevent.

Replaced with one rule rather than three that could drift: `MayChange(isShared)` is consulted by
update, set-standing and delete alike, and `CanManage` is projected onto the view model so the
screen draws "shared — use only" instead of buttons it cannot honour. Four tests, and the two
screens re-driven to prove it.

This is the fourth slice running in which driving the screens found something 170-plus passing
tests did not. The pattern holds: **a guard is not verified until something has posted at the
action** — and this time the tests were not even wrong, they were simply all about one council.

### The migration

`20261209210659_CulturalCeremonyTypeTable`, rewritten by hand. The scaffold dropped
`CeremonyType` **first**, added `CeremonyTypeId` with a `Guid.Empty` default and no backfill,
then added a Restrict foreign key — so on a populated database it would have failed at the key
or left every event pointing at nothing, having already discarded the column that said what each
event was.

What runs instead: six preconditions (`THROW 50240`–`50245`, including that every stored ordinal
is in the range the enum defined); a `PRINT` of how many rows had each dead flag set, before they
go; the table; the 23 rows seeded per tenant, taken from the tenant table **and** from the events
themselves; a **nullable** column; the backfill joining on tenant and `LegacyOrdinal`; two
verifications (`THROW 50250`–`50251`: nothing left null, nothing pointing across a tenant); the
column made NOT NULL; and only then the three old columns dropped and the key added. `Down` reads
each event's ordinal back out of `LegacyOrdinal`, so it is genuinely reversible for the ceremony;
an event under a council's own ceremony becomes `Other`, which is the honest answer.

A note for the next one: the repo's working `THROW` pattern has **no** leading semicolon. The
`;THROW` form copied from the Module 03 migration is a syntax error here — six of them, and EF
rolled the whole migration back cleanly, which is the only reason that cost nothing.

Applied to `tms_local`, which had six events across four different ordinals, so the backfill was
exercised rather than assumed: 23 ceremonies seeded, 16 with ordinals, 7 new, all shared, **0**
events left without a ceremony and **0** pointing at another tenant's.

### Driven over HTTP

Both accounts, against the persistent `tms_local`. The ceremonies screen renders 24 in use, 0
retired, 1 added by a council, with 23 rows badged shared and standard, in life order rather
than alphabetical.

| | Result |
| --- | --- |
| Administrator adds a ceremony | stored shared (null council), `IsSystem` 0 though nothing posted it, by "Bootstrap" |
| Mokoena clerk adds one | stored against **Mokoena**, by "Lerato" |
| Duplicate name | refused — "Your council already lists a ceremony of that name." |
| Blank name | refused by the controller's ModelState |
| Retire | 302, gone from the event picker (25 → 24), still on its own screen |
| Retire twice | refused |
| Put back | offered again |
| Rename, then delete | both 302; **0 rows left** — the hard delete is real |
| Delete a standard ceremony | refused, naming the standard list |
| Delete one an event names | refused — "1 event(s) name that ceremony" |
| Delete an unknown id | refused, not thrown |
| Clerk retires / renames / removes a **shared** ceremony | all three refused; row untouched |
| Clerk does the same to **its own** | all three succeed |
| Administrator retires a shared one | succeeds — it is theirs to administer |

Confining the same account to Bakoena and signing in again: **23** in use, **0** of Mokoena's two
ceremonies on the list, **0** in the picker, **0** of Mokoena's events in the register, and all 23
shared rows showing "shared — use only". Restored to Mokoena afterwards.

Then the events themselves. An **Umgidi** was registered — a ceremony that did not exist in this
application yesterday — council stamped Bakoena from the village, status Scheduled though the
form posted `2`, `CreatedBy` "Lerato", and the register shows the ceremony's name. The same clerk
posting Mokoena's own ceremony: refused, nothing written. The administrator then retired Umgidi,
which took it out of the picker, and the clerk still corrected that event's dates and description
while **keeping** its now-retired ceremony — which is rule 36, and the reason the check is on the
ceremony being changed to rather than the one on the form.

### Seed

The events block names its ceremony instead of numbering it, and joins on the name per tenant, so
a disagreement between this file and the standard list leaves the event out and is reported
rather than filed under whatever ordinal came first. Two events were added — a Letsema, under a
ceremony the enum never had, and Ukubuyisa ha Radebe under a ceremony Mokoena added itself — along
with that Mokoena-owned ceremony, so the screen has a row belonging to one council and a Bakoena
clerk can be shown not seeing it.

Four counts in the summary are new: ceremonies listed, shared, council-owned, and two that must
be nil — *events under another council's ceremony* and *seeded events that found no ceremony*.
Both read **0**, twice, with identical counts on the second run.

### Tests

The suite is **772**, 0 failing, up from 717. The cultural-life files hold 184 of them: 36 + 13
closing gaps mutation testing found, 8 on an event's ceremony, and 39 on the ceremonies list
itself.

### Three gaps mutation testing found in Module 05's own tests

The run that was still going when this slice started had reached 8 of 82 and already found two
real holes, plus one equivalent mutant:

- **`event update name guard`** survived. The registration path's name check was covered three
  times over and the edit's not at all. Three tests added, over null, empty and whitespace.
- **`event update village guard`** survived, and this one is worth remembering. The test asserted
  only `IsError` and that the village was unchanged — both of which hold with the guard removed,
  because the council is then re-derived from the new village and `RefuseCouncilEscape` throws at
  the save. The row is still not written, so the test passed; but the clerk is told "an error
  occurred" instead of which field is wrong, and the refusal has moved from a rule to an
  exception. The test now asserts the message, and a second test names a village that does not
  exist at all, where no escape is possible and only the guard can refuse it.
- **`event headsman empty`** survived as an equivalent mutant: `HeadsmanId == Guid.Empty` → `false`
  changes nothing, because the existence lookup refuses an empty Guid anyway.

The same shape was then closed pre-emptively in the other two registers rather than discovered
one mutation at a time: a blank name, another council's village, a village that does not exist, a
negative fee and a reversed operating period on the school edit; reversed dates and an
unapprovable school on the initiate edit.
