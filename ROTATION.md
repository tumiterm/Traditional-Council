# Credential rotation runbook

**Why this exists:** six sets of live credentials were committed to `appsettings.json` and
are present in at least 8 commits of git history (`3bd4d5d`, `07896c0`, `d15b5d2`,
`8b0fcb5`, `e9648f5`, `54dc0f1`, `95b001b`, `1fe0651`). They exist in every clone, fork and
backup of this repository.

Moving them out of the file (already done) protects nothing on its own. **Rotation is the
fix.** Treat all of these as publicly known until replaced.

No actual credential values appear in this document.

---

## What to rotate

| # | Credential | Where it lives now | Where to rotate it | Downtime? |
| - | --- | --- | --- | --- |
| 1 | SQL Server login — server `SQL8005.site4now.net`, database `db_ac43c8_tribal`, user `db_ac43c8_tribal_admin` | `ConnectionStrings:DefaultConnection` | Your site4now hosting control panel | **Yes** — app is down between the password change and the config update |
| 2 | SMTP password for `apprentice@forek.co.za` | `EmailSettings:Password` | Mail hosting control panel for `forek.co.za` | Email sending only |
| 3 | WinSMS API key | `SMSSettings:SmsApiKey` | WinSMS account → API credentials | SMS sending only |
| 4 | Forek API password for `forekapi@forekinstitute.co.za` | `AppSettings:JwtPassword` | Whoever administers `forekapi.dreamline-ict.co.za` | Calls to that API only |
| 5 | PayFast **merchant key** and **passphrase** | `PayFast:MerchantKey`, `PayFast:Passphrase` | PayFast merchant dashboard → integration settings | Payments only |
| 6 | IronPDF licence key | was hardcoded in `Program.cs` | Not a rotation — the exposed key was a **trial that expired 26 Aug 2025** | PDF output is watermarked until resolved |

### Notes before you start

- **`PayFast:MerchantId` does not need rotating.** It is an account identifier, not a
  secret. Only the merchant key and passphrase are credentials.
- **The PayFast passphrase must match the dashboard exactly.** It is an input to the
  signature hash, so a mismatch silently breaks every payment signature rather than
  producing a clear error. Change it in the dashboard and in config together.
- **PayFast is currently non-functional anyway** (the signature is computed and discarded —
  see `PROJECT-AUDIT.md` #8). Rotating now is still correct; it just will not make payments
  work on its own.
- **Do #1 last, or during a maintenance window.** Everything else degrades one feature; the
  database password takes the whole application down until config catches up.

---

## Order of operations, per credential

### 1. Rotate at the provider

Change it in the provider's own control panel. Where the provider supports two active
credentials at once (some API providers do), create the new one before revoking the old —
that removes the downtime window entirely.

### 2. Update local development

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<new connection string>" --project ForekBase.Web
```

Replace the key and value for each credential you rotate. The full key list is in
[README.md](README.md) under *Configuration*. Confirm what is stored (keys only, no values
are printed by this command in a useful form — treat the output as sensitive regardless):

```powershell
dotnet user-secrets list --project ForekBase.Web
```

### 3. Update hosting

Set the same keys as environment variables, with `:` replaced by `__`:

```
ConnectionStrings__DefaultConnection
EmailSettings__Password
SMSSettings__SmsApiKey
AppSettings__JwtPassword
PayFast__MerchantKey
PayFast__Passphrase
IronPdf__LicenseKey
```

On site4now this is the application settings / environment variables section of the site
configuration. Recycle the app pool afterwards so the new values are read.

### 4. Verify

- App starts and reaches the database — check `/health` returns `Healthy`, then sign in.
- Send a test email and a test SMS from the relevant screen.
- PayFast: leave `PayFast:IsSandbox` as `true` and confirm the sandbox still accepts the
  request before switching anything to live.

---

## After rotating: confirm nothing secret is in the working tree

```powershell
git grep -nIE "(Password|Passphrase|ApiKey|MerchantKey|LicenseKey)\s*[:=]\s*[\"'][^\"']+[\"']" -- "*.json" "*.cs" "*.config"
```

Any hit should be an empty string, a placeholder, or a comment. Also re-check the orphan
project, which has its own config file:

```powershell
git grep -nI "ConnectionStrings" -- "*.json"
```

---

## Deciding about git history

Rotation makes the committed values worthless, which is the important part. Purging history
is optional and has a real cost — it rewrites every commit hash, so anyone with a clone must
re-clone.

**Recommended:** rotate, and leave history alone. The old values no longer open anything.

**If you do want history purged** (for example because the repository will be made public,
or an auditor requires it), the mechanics are:

1. Ensure every collaborator has pushed; a rewrite will orphan unpushed work.
2. Use `git filter-repo` (preferred) or BFG Repo-Cleaner to strip the values or the file
   from history.
3. Force-push all branches and tags.
4. Everyone else deletes their clone and clones fresh.
5. If the remote is GitHub, also ask support to garbage-collect, as the old objects stay
   reachable by SHA for a time.

Do not attempt step 2 without a full backup clone of the repository first.

---

## Also worth closing while you are in the provider consoles

- **`AllowedHosts` is `"*"`** — set it to the real hostname(s) in production so the app
  rejects unexpected `Host` headers.
- **IronPDF** — decide between buying a licence and migrating to QuestPDF (MIT). PDF
  generation produces watermarked output until then.
- **Seeding** — the next production start will create a SuperAdmin whose generated password
  is written to the log once, unless you set `Seed:AdminPassword` first. Set
  `Seed:Enabled` to `false` once the administrator account exists.
