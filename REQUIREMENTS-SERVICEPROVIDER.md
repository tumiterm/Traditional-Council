# ServiceProvider — what the register is, and what it now does

**No specification was received for this entity.** Every other document in this set traces a
numbered list somebody wrote down; this one does not, and saying so matters more than making
the table look the same. What there is, is one sentence from the person who owns the product:

> these are just people/business who are offering their services registered in a village

and one design decision taken from it, in answer to a direct question about where a provider
with no village belongs:

> Village optional, no village = shared

Everything below is derived from those two statements and from what the code and the four
consuming features already assume. Where a derivation is a guess rather than a reading, it is
marked **Assumed** and is the first thing to check against a real specification when one
arrives.

Assessed and built at commit `7e1d9ec` (Module 03 Phase H, the places and the people in them).

---

## What the register holds

A service provider is one record with four consumers, which is why it cannot simply be a
village business:

| Consumer | Points at it as | What it is |
| --- | --- | --- |
| `SpazaHawker.ServiceProvidersId` | the trader | A spaza shop or hawker in a village |
| `BurialRecord.ServiceProvidersId` | the undertaker | A funeral parlour, usually serving several councils |
| `ProjectSubcontractor.ServiceProviderId` | the subcontractor | A business engaged on a council project |
| `Project.ServiceProviders` | *nothing* | A collection no service and no view reads — see below |

Those first three are the reason village had to be optional. A spaza shop is in a village. An
undertaker serving the district is in none of them, and inventing one to put them in would be
a false record that every council then has to work around.

---

## The rule, as built

1. **A provider registered in a village belongs to that village's traditional council**, and
   is scoped exactly like a resident: `TraditionalCouncilId` is derived from the village by
   `ApplicationDbContext.StampCouncilFromVillage` on every save, and no form, view model or
   service can set it.
2. **A provider with no village is shared with every council of the tenant.** Its council is
   `NULL`, and the council query filter admits a `NULL` council for this entity alongside the
   signed-in user's own. This is the same treatment municipal wards and ward councillors
   already had.
3. **Whether a provider is shared is a decision for an unconfined administrator.** A clerk
   confined to one council may *register* a shared provider, but may not move an existing one
   across that line in either direction — neither handing their council's trader to everybody
   nor taking the district undertaker out of the other councils' reach.
4. **The owner is a link, not a copy.** Where the business is run by somebody already on the
   residents' register, `CommunityMemberId` points at that record rather than repeating the
   name and number — requirement 3's "no second copy of a person", applied here. Optional,
   because a company engaged on a project usually is not a resident.
5. **A provider is deactivated, never deleted.** A burial record points at its undertaker and
   a project at its subcontractor, so removing the row would take the history of work already
   done with it. Same treatment as a council (requirement 47).

---

## What was wrong, and is now not

| | What it did | Now |
| --- | --- | --- |
| Scoping | Every council in a tenant saw every other council's traders, undertakers and contractors. The entity had no village and no council at all. | `VillageId`, `TraditionalCouncilId`, and the council filter, with the shared case built in |
| The edit | `_mapper.Map(entity, viewModel)` — arguments reversed — copied the stored row onto the incoming form and discarded every change. Only the operational status survived. The screen said "Service Provider Successfully Updated". | The editable fields are assigned by hand, and the edit is tested |
| The delete | Called the repository's `DeleteEntityAsync`, whose soft-delete branch is `//entity.IsActive = false;` — commented out. Said "Successfully Deleted" and changed nothing. | Deactivates: clears `IsActive`, sets the status to Suspended, keeps the record |
| The status dropdown | Posted `id` and `status` to the full edit action, and only worked *because* that action threw away the empty name, type and contact person it was sent along with them. | `SetOperationalStatus`, an operation of its own. A status the model binder cannot read is refused rather than quietly becoming Submitted |
| The audit columns | `"System"` on every write, so the record of who did what said nothing. | The signed-in user, `"System"` only when nobody is signed in |
| The duplicate check | Read every row regardless of `IsActive`, so a closed provider held its name for ever — and read across councils, so one council was told about another's register. | Active rows only, within what this user can see, excluding the record being edited |
| The permit upload | Any extension, any size, written into `wwwroot/Logos`, which the static-file middleware serves to anybody who guesses a name. The error text said "Failed to upload logo for municipality". | An allow-list, a 5 MB limit, a name built entirely from a new identifier, written outside the web root and handed out by an action that checks who is asking |
| The permit link | Pointed at `DownloadMedicalCert`, an action that has never existed on this controller: a 404 on every row that had a permit. | `DownloadPermit`, by provider identifier, so the council filter decides what can be asked for |
| The permit rule | Demanded of every registration, while the form called the field "Optional" and the success message said only some providers need one. Three places disagreed. | Optional, as the form and the message said |
| The views | `GetServiceProviderById` and `EditServiceProvider` both returned `View(model)` with no such view in the project, so both threw. The POST's error path threw a second time on top of the first. | Both exist. The register links to them, and to deactivation |
| Dead controls | "Refresh Status" had no handler anywhere in the file. The toast said "Status updated & notification queued" — nothing in the application queues a notification. | Replaced by Open, Edit and Deactivate. The toast says what happened, and shows the refusal when there is one |
| `Project.ServiceProviders` | An inferrable collection navigation nothing reads, which gave the table a shadow `ProjectId` column saying a provider belongs to at most one project. It does not: `ProjectSubcontractor` is the join that says so. | Ignored in the model, and the column dropped by a migration that first checks every value is `NULL` |

---

## Derived requirements, and where each stands

| # | Requirement | Status |
| --- | --- | --- |
| 1 | A person or business offering services can be registered | **Met.** `AddServiceProviderAsync`, and the registration screen |
| 2 | A provider is registered in a village | **Met.** `VillageId`, and a village list on the form confined to this user's council |
| 3 | A provider need not be in a village, and is then available to every council | **Met.** Null village, null council, and the filter's shared branch |
| 4 | A provider belongs to the council of the village it is registered in | **Met.** Derived centrally from the village; 11 tests, mutation-tested |
| 5 | A council sees its own providers and the shared ones, and no others | **Met.** Asserted on the context, and verified over HTTP with two accounts |
| 6 | A provider may be linked to the resident who runs it | **Met.** `CommunityMemberId`, refused if the resident is not one this user can see |
| 7 | A provider's details can be corrected | **Met.** This is the defect above; now assigned by hand and tested |
| 8 | A provider's operational status can be set | **Met.** Its own operation, with the enum checked at both the action and the service |
| 9 | A provider can be closed without losing the work linked to it | **Met.** Deactivation |
| 10 | A permit can be attached and retrieved | **Met.** Allow-list, size limit, outside the web root, retrieved through the council filter |
| 11 | Who registered or changed a provider is recorded | **Met.** The audit columns record the signed-in user |
| 12 | A provider has contact details without a second copy of them | **Met.** The contact row is built by the service with its own identifier; it used to take `ContactDetailsId` from the form, which is an empty Guid on a registration and a pointer at somebody else's contact row on a crafted post |
| 13 | Which providers worked on which project | **Partial.** `ProjectSubcontractor` is the join and exists; the project screens are a later slice |
| 14 | A provider's permit expiry is tracked and warned on | **Missing.** There is no expiry date on the entity. **Assumed** to be wanted — a permit with no expiry is a permit nobody can be asked to renew |
| 15 | A provider is rated or reviewed on work done | **Missing. Assumed**, and deliberately not built: nothing in the product asks for it and inventing a rating scheme without a specification would be the wrong kind of guess |
| 16 | A provider's category or trade is recorded | **Met.** `eServiceProviderType` and `eBusinessType`, both on the form |
| 17 | Only authorised users may register or change a provider | **Partial.** Authenticated and council-scoped; there is no per-screen role grant for this register yet, and there is still no role-management screen anywhere in the application |

---

## Known gaps, stated rather than left to be found

- **Requirement 14, permit expiry.** Not built. It needs a date on the entity, a migration and
  a place on the screens, and it needs somebody to say what happens when one lapses.
- **`TradingService.MapToEntity`** assigns the `ServiceProvider`, `CommunityMember` and `Ward`
  navigations straight from a posted view model — the same mass-assignment shape already
  recorded against `CreateDeathReportEntity`. It touches this entity and is **not** fixed by
  this slice. Recorded in `PROJECT-AUDIT.md`.
- **Permits already on disk.** Rows written before this slice name a file under
  `wwwroot/Logos`. `DownloadPermit` will not serve them: it looks only in the permit folder
  and checks the extension. That is a deliberate 404 rather than a path that reaches back into
  a served directory. Nothing in `tms_local` has one.
- **A shared provider is editable by any council's clerk.** That follows from being shared and
  is the same as municipal wards and ward councillors today. Whether it should instead be
  administrator-only to *edit*, as it already is to *share*, is a question for a specification.
- **Village codes.** The demo village Makeneng has no `Code`, so the dropdown reads
  `() - Makeneng`. A seed gap, not this slice's, but visible on this screen.

---

## How this was checked

- **35 tests** in `ForekBase.Tests/Vendors/ServiceProviderTests.cs`, all passing; **593** in
  the suite, 0 failing.
- **Mutation testing**, one mutation at a time, on every guard this slice added: 17 run, 15
  caught, 2 survivors. Both survivors are equivalent mutants today and are documented in
  `PROJECT-AUDIT.md` with the reason and what would make them bite.
- **Driven over HTTP** against the persistent `tms_local` database with two real accounts, an
  unconfined administrator and a clerk confined to Mokoena: the register, the registration
  form's village list, the detail and edit screens, the status action, the permit upload and
  download, the deactivation, and every refusal. One defect — a status outside the enum being
  silently bound to Submitted — was found this way and could not have been found by the unit
  tests, which call the service directly and so reach a guard the model binder had already
  bypassed.
- The four providers the checks were run against are in
  `ForekBase.Infrastructure/Data/Seed/local-demo-data.sql` and are in `tms_local` now.
