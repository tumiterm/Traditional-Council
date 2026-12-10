# Cultural life — events, initiation schools, initiates

**No written specification was received for these three registers.** What there is, is two
design decisions taken in answer to direct questions, and one piece of South African law that
decides the hardest rule in the module for us.

The decisions:

> Village required

— an event's village is required, and its council is derived from that village exactly as a
resident's is.

> 16 floor, consent under 18

— nobody under 16 is admitted to initiation; a person of 16 or 17 is admitted only with
recorded parental consent; from 18 he consents for himself.

The law that rule comes from is **section 25 of the Customary Initiation Act 2 of 2021**, which
is also why `IsParentalConsentGranted` is a column that now means something: the previous rule
refused everybody under 18, so the only people consent could ever apply to were already turned
away.

Everything else below is derived from the code, from the four screens, and from what the
registers are evidently for. Where a derivation is a guess rather than a reading it is marked
**Assumed**, and that is the first thing to check against a real specification when one
arrives.

Assessed and built at commit `f780e8b` (Module 05, cultural life).

---

## What the three registers hold

| Register | Entity | What it is | Whose council |
| --- | --- | --- | --- |
| Cultural events | `CulturalEvent` | A ceremony a village holds — initiation, umhlanga, a harvest celebration, a clan meeting | The village's |
| Initiation schools | `InitiationSchool` | A school registered to perform initiations, with a permit and a practice number | The village's |
| Initiates | `CircumcisionInitiate` | A young man registered for a season at a school, and what came of it | **The resident's** |

The third row is the one worth reading twice. An initiate's council follows the **resident**,
not the school he is placed at. A young man may be initiated at a school across a council
boundary — that is ordinary — and if he does not come home it is his own council that has to
answer for it, to his family and to the provincial house. Deriving his record's council from
the school would put a death on the wrong council's register.

That required generalising the council derivation itself. It used to be "a row's village"
(`VillageDerived`); it is now "a row's owner" (`CouncilDerived` → `CouncilSource(ForeignKey,
Owner)`), with two owners in use — `Village` and `CommunityMember`. The owner is *named* in the
configuration rather than assumed, and `ApplicationDbContext.CouncilOfOwner` throws loudly for
an owner it has no branch for, so a future entity cannot quietly derive a council from a row
that has none.

---

## The rule, as built

1. **An event is held in a village, and belongs to that village's council.** The village is
   required; `TraditionalCouncilId` is derived by `StampCouncilFromOwner` on every save and no
   form, view model or service can set it.
2. **A school stands in a village, and belongs to that village's council.** Same derivation.
3. **An initiate belongs to the council of the resident he is**, derived from
   `CommunityMemberId`.
4. **A school is Pending until somebody with the authority to approve it decides otherwise.**
   `Status`, `DateApproved`, `DateRegistered` and `ContactId` are set by the service and never
   by the registration form.
5. **An approval is given against a permit that is actually on file.** A school holding no
   permit document with a stored file cannot reach Approved.
6. **A refusal or a suspension has to carry a reason.** The school is told what the remarks
   say, so an unexplained refusal is not reviewable and the applicant cannot act on it. An
   approval needs none.
7. **An approval date is written when the approval is given, and only then** — cleared when the
   school moves off Approved, and kept as it was when an already-approved school is approved
   again, because pressing the button twice is not a second approval.
8. **Only an approved, active school may take initiates**, and it is the only kind the
   placement picker offers.
9. **Nobody under 16; 16 and 17 with recorded consent; 18 and over for himself.** The age comes
   from the recorded date of birth, failing that from the identity number, and where neither
   can be read the registration is refused *saying so* rather than guessed at.
10. **An outcome is its own operation, and a fatality has to be described.** The description is
    cleared if the outcome is later corrected, so no account of a death is left standing
    against a man who came home.
11. **A registration recording a fatality cannot be withdrawn.** The register exists so that a
    death at an initiation school is on record.
12. **A school holding initiates whose initiation is not closed off cannot be withdrawn.**
13. **Nothing is deleted.** All three registers close the record (`IsActive = false`) — an
    event is also marked Cancelled and a school Suspended — and keep it.
14. **A permit and a medical certificate are asked for by identifier, never by path**, and
    answered through the council filter. Both are written outside `wwwroot`.

---

## What was wrong, and is now not

| | What it did | Now |
| --- | --- | --- |
| Scoping | None of the three entities had a council. Every council in a tenant read — and edited — every other council's ceremonies, schools, initiates and fatalities. | `TraditionalCouncilId` on all three, derived centrally from the village or the resident, with the council query filter and `RefuseCouncilEscape` |
| **Arbitrary file read** | `FileDownload(string filePath)` took a path from the query string and handed it to `File()`. Any authenticated user could ask for any file the process could read. | The action is gone. `DownloadPermit(id)` and `DownloadMedicalExamination(id)` read the stored name through a council-scoped service method, refuse a name containing a directory separator or an off-list extension, and serve with `PhysicalFile` |
| **Health data in `wwwroot`** | Medical examination certificates were written under `wwwroot`, which `UseStaticFiles` serves to anybody who guesses a name — no authentication, no council. | Written to `Uploads/MedicalExaminations` under the content root, reachable only through the authenticated, council-filtered action. Verified over HTTP: the folder answers 302 to the sign-in page, not the file |
| **A school approving itself** | The registration form posted `Status`, `DateApproved`, `DateRegistered` and `ContactId` straight through a two-way AutoMapper profile onto the stored row. An applicant could register a school as already approved, and date the approval before the registration. There was no approval action anywhere — the form *was* the approval. | All four are the service's. `SetSchoolStatusAsync` is the approval, with the permit requirement and the reason requirement on it |
| The event edit | `_mapper.Map(existingEvent, model)` — the stored row onto the incoming form, arguments reversed — so the entity was never touched and everything typed was discarded. Six fields were then copied from a second view model bound off the same form; the other ten could not be corrected at all, while the screen reported "Successfully Updated". | Every field assigned by hand; the status excluded and moved to its own operation. Proved over HTTP: ten fields changed in one post, and a posted `Status` ignored |
| The initiate edit | Same reversed mapping. Only the status and the fatality detail survived, because they were copied from a second view model afterwards — neither of which belongs on an edit form. | Assigned by hand; the outcome and its description are `SetInitiateOutcomeAsync`'s |
| The initiate edit's guard | `Guard.AgainstNull(circumcisionInitiateViewModel, nameof(existingInitiationSchool))` — the name was the loaded entity's, the value tested was the view model's, which is never null by that point. A missing initiate walked past it and dereferenced on the next line. | Checked, on the right variable, and returned rather than thrown |
| The three deletes | All called `Repository.DeleteEntityAsync`, whose soft-delete branch reads `//entity.IsActive = false;` — commented out. All three reported success and changed nothing; the rows were back on the next page load. There was no delete action on the web for events at all. | Each service closes the record itself, and each has an action and a button |
| The age rule | Refused everybody under 18, which was wrong in both directions: it turned away the 16- and 17-year-olds the Act admits with consent, and made `IsParentalConsentGranted` unreadable. The age was taken from the identity number with `isSouthAfrican: true` hard-coded, so the "not configured for non-South Africans" refusal below it could never fire, and a number of the wrong length threw `ArgumentException` into the catch and was reported as "an unexpected error". | The 16/18 rule, from the recorded date of birth first and the identity number second, and a refusal that names the problem when neither can be read |
| Placement | Nothing checked the school. An initiate could be placed at a school that does not exist, one that had been withdrawn, or one that had been rejected or suspended — the register's whole purpose inverted. | Missing, withdrawn and not-approved are each refused, each saying which |
| The duplicate checks | `Name == name` across the whole register with no regard for `IsActive` or for council: a withdrawn event or school held its name for ever, one village's entry blocked every other village's, and a man whose registration had been withdrawn could never be registered again. | Events: same name, same village, overlapping dates, active only, excluding itself. Schools: active only. Initiates: active registrations only |
| The event dates | `ValidateEventDates` was handed `model.EndDate.Value` from *outside* the try block, so registering a one-day ceremony with no end date threw `InvalidOperationException` straight out of the service. Nothing checked an end before a start, a date in the past, or an absurd span. | The end date is optional and treated as the start when absent; start-after-end, already-ended and over-30-days are each refused |
| The school dates and fee | Neither operating date was checked, so a school could be recorded as closing before it opened — and an initiate's season is read off those two dates. A negative registration fee was accepted. | Both checked, and a negative fee refused |
| The practice number | Nothing checked it, so two schools could claim the same one and a municipality asked to confirm a permit would not know which school it had issued it to. | Unique among active schools, excluding the one being edited, and still optional — a school is registered before the number comes through |
| The permit row | Created unconditionally, with a null `FilePath` when nothing had been uploaded. The register's permit count included schools with nothing behind the link. | Created only when a file was actually stored |
| **The implicit `[Required]`** | `SetSchoolStatus(… string adminRemarks …)` and `SetInitiateOutcome(… string fatalityDetail …)`. The web project has nullable reference types on, so MVC puts an implicit `[Required]` on a non-nullable string parameter: `ModelState` was invalid whenever no remarks were posted, and **approving a school and recording any outcome but a fatality were refused** with "That is not an approval status." before the service's own rule was reached. | Both parameters are `string?`. Whether text is required depends on which decision it is, and that is the service's to decide |
| The status dropdowns | Posted into the full edit action. | `SetEventStatus`, `SetSchoolStatus` and `SetInitiateOutcome`, each its own operation, each checked at the action (`ModelState`, for a value the binder could not read) **and** at the service (`Enum.IsDefined`, for a caller that is not a form) |
| The registers' counts | `GetInitiationSchools.cshtml` counted approved, pending and refused schools by comparing a `string` to an enum, so all three chips read zero on every load. | Counted on the enum |
| Dead links | Every row's permit link pointed at `TraditionalCouncilDetail`; the initiates' certificate link pointed at `DownloadMedicalCert`, which has never existed on that controller. | An approval modal, a withdraw button, and the two download actions |
| The audit columns | `"System"` on every write. A death at an initiation school was recorded by nobody. | The signed-in user; `"System"` only when nobody is signed in |
| The view models | Carried entity navigations (`Headsman`, `Village`, `Ward`, `CommunityMember`, `InitiationSchool`, `Municipality`), so a form could bind an entity graph, and `FilePath` / `MedicalExaminationFilePath`, so a stored file name reached the page. | Display scalars only; the file-name properties are ignored in both directions by the mapping profiles |
| `EventPartialViewModel`, `CircumcisionPartialViewModel` | Existed *because* the mapper arguments were reversed: the service destroyed the first view model, so the same form fields were bound a second time into a partial. | Deleted. No view referenced them |
| `eEventStatus` | Had no member for an event that had taken place, while `CulturalEvent`'s own summary had always offered "Scheduled, Completed, Cancelled". | `Completed`, appended last — these are stored as ordinals, and inserting it in its natural position would have renumbered every event already on a register |
| Delete behaviour | `CircumcisionInitiate → CommunityMember` was Cascade: deleting a resident would have taken the record of his initiation, fatality included, with him. | `Restrict` on all five relationships of the three entities |

---

## Derived requirements, and where each stands

| # | Requirement | Status |
| --- | --- | --- |
| 1 | A village's ceremonies can be recorded and listed | **Met.** The register, and the registration form |
| 2 | An event belongs to the council of the village it is held in | **Met.** Derived centrally; mutation-tested |
| 3 | A council sees its own ceremonies and no others | **Met.** Asserted on the context and verified over HTTP with two accounts |
| 4 | An event is organised by a headsman on the register | **Met.** Required, and the village list is built from that headsman's jurisdictions through the council filter |
| 5 | An event's details can be corrected | **Met.** This was the reversed-mapper defect; proved over HTTP |
| 6 | An event's standing can be moved as plans change | **Met.** `SetEventStatus`, with `Completed` added |
| 7 | The same ceremony recurs, and two villages hold ceremonies of the same name | **Met.** The clash rule is name + village + overlapping dates, not a global name |
| 8 | An event can be cancelled without losing the record | **Met.** Withdrawn and marked Cancelled |
| 9 | A school can be registered, with its instructor, period, fee and permit | **Met.** |
| 10 | A school belongs to the council of the village it stands in | **Met.** |
| 11 | A school is approved, refused or suspended by somebody with that authority | **Partial.** The operation exists, is separate from registration, and requires a permit and a reason. There is still **no role-management screen anywhere in the application**, so "somebody with that authority" is today "an authenticated user of that council" |
| 12 | An approval is given against a permit | **Met.** Refused without one |
| 13 | A practice number identifies one school | **Met.** Unique among active schools |
| 14 | A permit can be attached and retrieved | **Met.** Allow-list, 5 MB cap, a name built from a new identifier, outside the web root, retrieved by identifier through the council filter. Round-tripped over HTTP |
| 15 | A school cannot be withdrawn out from under its initiates | **Met.** |
| 16 | A resident can be registered as an initiate | **Met.** |
| 17 | An initiate's record belongs to his own council, not the school's | **Met.** The council is derived from the resident |
| 18 | Nobody under 16 is admitted | **Met.** Act s25 |
| 19 | 16 and 17 need written parental consent | **Met.** Act s25; `IsParentalConsentGranted` now decides something |
| 20 | An initiate is placed at an approved school | **Met.** Missing, withdrawn and unapproved each refused |
| 21 | A medical examination certificate can be attached and retrieved | **Met.** Outside `wwwroot`, through an authenticated council-filtered action |
| 22 | What came of an initiation is recorded | **Met.** `SetInitiateOutcome` |
| 23 | A fatality is described, and stays on record | **Met.** The description is required, and the record cannot be withdrawn |
| 24 | Who registered, changed, approved or closed anything is recorded | **Met.** |
| 25 | A council's ceremonies and schools are reported to the municipality and the provincial house | **Missing. Assumed.** The Act requires reporting; nothing in the application produces a return of any kind. Needs somebody to say what the return looks like |
| 26 | An initiate is a male resident | **Missing.** Nothing checks `Gender`. A female resident can be registered as a circumcision initiate today |
| 27 | A school has a maximum number of initiates | **Missing. Assumed** — plausible and in the spirit of the Act, but no capacity column exists and nothing in the product asks for one |
| 28 | A season has a declared start and end per council | **Missing. Assumed.** The Act works in declared initiation seasons; today each school carries its own operating period and nothing checks an initiate's dates against it |
| 29 | A permit expires and is renewed | **Missing.** Same gap as the service provider's permit: there is no expiry date, so a permit nobody can be asked to renew |

---

## Known gaps, stated rather than left to be found

- **Requirement 26, an initiate's sex.** Nothing refuses a female resident. It is one guard and
  one test; it is left out because the register also has to serve `Umhlanga` and because
  nothing has said whether a girls' initiation uses this register or another. It should be
  decided, not inferred.
- **Requirement 11, who may approve.** The approval is a separate operation and the right
  shape, but any authenticated user of the council can perform it. This is the same hole the
  previous four modules recorded: there is no screen for granting roles.
- **Requirement 28, the season.** An initiate's dates are checked against each other and
  nothing else — not against his school's operating period, and not against a council season,
  because no council season exists.
- **Cross-council placement.** `FindSchoolAsync` reads the school through the council filter, so
  a council can only place an initiate at a school it can see. A young man initiated across a
  boundary therefore cannot be recorded against the school he actually went to. The refusal
  says so rather than pretending the school is not there. Making it work needs a rule about
  which councils may see each other's approved schools.
- **A headsman is offered to every council.** `Headsman` carries no council, so the organiser
  list on the event form shows both councils' headsmen. It is cosmetic — the event's council
  comes from the village, and the village list *is* scoped, so a Mokoena clerk picking Bakoena's
  headsman is offered no village at all — but it is untidy and a confined clerk should not be
  reading another council's officials from a dropdown.
- **The seeded permit file names have no files.** `local-demo-data.sql` names
  `seed-permit-tshiame.pdf` and two others, because an approved school must hold a permit and
  the script cannot write files — and no permit document of anybody's belongs in version
  control. Those three links 404 until a real permit is uploaded through the screen. One was
  uploaded during verification and round-trips correctly.
- **The register shows withdrawn rows.** All three registers list closed records with a marker,
  as the service provider register does. Consistent, and **Assumed** to be wanted.
- **`TradingService.MapToEntity`** still assigns navigations straight from a posted view model.
  Untouched by this slice; recorded in `PROJECT-AUDIT.md`.

---

## How this was checked

- **124 tests** across `ForekBase.Tests/CulturalLife/` — `CulturalEventTests` (36),
  `InitiationSchoolTests` (44) and `CircumcisionInitiateTests` (44) — all passing; **717** in
  the suite, 0 failing.
- **Mutation testing**, one mutation at a time, over every guard the slice added — see
  `PROJECT-AUDIT.md` for the run and for each survivor with the reason it survived.
- **Driven over HTTP** against the persistent `tms_local` database with two real accounts, an
  unconfined administrator and a clerk confined to Mokoena: all five screens, the village list
  behind the organiser picker, registration and editing, all three status operations, both
  uploads and both downloads, and every refusal. Three defects were found this way that the
  unit tests could not reach, because they call the services directly and so sit past the model
  binder and past MVC's validation:
  1. the implicit `[Required]` that made approving a school impossible;
  2. an already-approved school being re-dated when the button was pressed again;
  3. the event form's village list being empty, because the seeded headsmen held no
     jurisdictions and a village is now required — so no event could be registered at all.
- The rows every check was run against are in
  `ForekBase.Infrastructure/Data/Seed/local-demo-data.sql` and are in `tms_local` now: four men
  of initiation age, two chiefs and two headsmen with jurisdictions, five events across both
  councils, four schools in all four states, and four initiates including one fatality.

---

## Addendum: the ceremonies a council holds (2026-12-09)

Asked after the slice was built: *"Obviously there are more Cultural Events than just
circumcision. have we catered for others? things like reed dance & others i dont know."*

The honest answer was: yes as a diary, no as a list. The events register was always generic —
every event carried a ceremony type, a tribe, an audience and a significance, and filtered on
all four — but the **list** of ceremonies was `eCulturalCeremonyType`, an enum of sixteen
members, and that list was wrong in three ways.

**It could not be changed.** Adding a ceremony meant a code change and a deployment. Reordering
was impossible, because stored events held the ordinals — the same reason `eEventStatus.Completed`
had to be appended to the end of its enum rather than put where it belongs.

**It mixed categories.** `BasothoMoshoeshoeDay` is a public holiday. `XigubuXibelani` is a dance
style. `SanKhoiTraditionalCeremonies` is a catch-all for two peoples rather than a ceremony.
`Incwala` is Eswatini's first-fruits and duplicates `UmkhosiWokweshwama`.

**It was missing most of a life.** No Umgidi — the welcome home after initiation, which the
register next door exists for. No Intonjane, no Imbeleko, no Ukubuyisa, no lobola negotiations,
no rainmaking, and no communal work party. The gap was found by accident during this slice's own
HTTP verification: an event called "Letsema 2027" was registered, and the only type that fitted
the Basotho work party was `Other`.

### The decision

Put to the user as a choice between widening the enum and a configurable table, together with
what to do about two flags that were stored and read by nothing. The answer: **"configurable
table, and drop the dead flags for now."**

### What was built

A `CulturalCeremonyType` row, following the shape Module 03 established for `CouncilPosition` —
entity, a static rules class holding the standard list, a migration that seeds it, a startup
seeder for tenants created later, and the screen that maintains it. `CouncilPosition`'s own
remarks record the argument: a table without a screen is an enum with a slower lookup, so the
screen is not a later phase.

| | Before | Now |
| --- | --- | --- |
| The list | `eCulturalCeremonyType`, 16 members | 23 seeded rows, extended per council |
| Adding one | code change + deployment | a form |
| Reordering | renumbers every stored event | `DisplayOrder`, gaps of ten |
| Taking one out | not possible | retired; events that name it stay readable |
| Per council | one national list | shared list + each council's own additions |
| On an event | `CeremonyType` int | `CeremonyTypeId` → the row |

The 23 are the original 16 — kept, every one, so no stored event lost its meaning — plus the
seven the enum never had: Umgidi, Intonjane, Imbeleko, Lobola Negotiations, Ukubuyisa, Letsema
and Mokete wa Pula. The four miscategorised members are seeded with their description saying so
and the advice to retire them.

The list is **national, not regional**. A council in QwaQwa does not hold the ceremonies one in
Venda holds, and neither this file nor a dropdown decides which: a council retires what it does
not hold and adds what it does.

### The rules

30. **A ceremony belongs to every council, or to one.** `TraditionalCouncilId` null means shared
    — the same arrangement a service provider with no village has, enforced by the same query
    filter and the same `SharedWhenNull` entry. The standard list is shared; a council's own
    addition carries that council.
31. **Whose a new ceremony is follows from who adds it,** not from what was posted: a confined
    clerk's is their council's, an unconfined administrator's is every council's. `IsSystem` is
    the service's too — a posted `true` is ignored, the same hole the self-approving school had.
32. **A shared ceremony can be used by any council and changed by none of them.** Renaming,
    retiring or removing a shared row from one council's screen would change it on every other
    council's event form. One rule — `MayChange` — covers all three operations, and the screen
    draws "shared — use only" instead of buttons.
33. **A council's own ceremony is entirely its own:** rename, reorder, retire, put back, remove.
34. **Retiring is not deleting.** A retired ceremony leaves the event form and stays on the
    ceremonies screen and on the events that name it. Removal is for a row that is not part of
    the standard list and that no event names — and it is a real delete: the repository is
    constructed with `useSoftDelete: false`, because the base class's soft-delete branch has the
    line that clears `IsActive` commented out and so reports success having changed nothing.
35. **An event cannot name a ceremony its council may not use** — one that does not exist, one
    belonging to another council, or one retired. One message for all three, as `NoSuchVillage`
    carries two: which it was is not something a refusal should confirm.
36. **An event already naming a retired ceremony can still be corrected.** The check is on the
    ceremony being *changed to*, not the one on the form. A council that retires Moshoeshoe Day
    has not said last year's gathering never happened, and a clerk fixing its end date should
    not be made to call it something else. The edit screen puts the event's own ceremony back
    into the picker, marked `(retired)`.
37. **Two ceremonies of one name in one council are refused,** by the service and by a filtered
    unique index on `(TenantId, TraditionalCouncilId, Name) WHERE IsActive = 1`. Filtered, so a
    council can add back a ceremony it once retired; per council, so one council's choice of
    words does not block another's.

### The two flags

`NotifyParticipants` and `RequiresAttendanceTracking` are gone — columns, view-model properties,
form switches, the two alert panels that said "Notifications will queue after successful save"
and "Attendance tracking activated for this event", and the script that drove them.

Both were stored, shown, and read by nothing. There is no attendance entity anywhere in
`ForekBase.Domain/Entities/Events/` and nothing in the application queues a notification, so a
clerk ticking either was promised something that would never happen — the same shape as the
"Status updated & notification queued" toast removed from the provider register in Module 04.
The migration counts the rows that had them set and prints the counts before dropping the
columns, because that is the last record anybody will have of it.

When an attendance register is built it can bring its own switch, and then the switch will mean
something.

### Still not catered for

- **No event has participants.** Umhlanga has maidens, uMemulo honours one young woman, a
  wedding has a couple, and none of them can be recorded. `CircumcisionInitiate` is the only
  register of people, and it exists because the Customary Initiation Act demands a register of
  initiates and reporting on fatalities. Nothing else does, so nothing else has one. This is the
  real remaining gap in "catering for other ceremonies", and it is a module, not a guard.
- **No attendance.** Deliberately: see above.
- **A council cannot retire a shared ceremony for itself alone.** It can add its own and use
  that, or ask an administrator. Per-council retirement of a shared row needs a row per council
  to record the override, which is a feature rather than a fix, and a decision about what
  "retire" should mean.
- **A renamed seeded ceremony gets its original name back.** The startup seeder keys on the
  name, so a council that renames a shared row will see the original reappear. Shared rows are
  not a council's to rename (rule 32), so this only bites an administrator who renames one.
- **No audience for maidens.** `eTargetAudience` has Women, Youth and Children but nothing for
  the maidens an Umhlanga is actually for. Cosmetic, and an enum again — a candidate for the
  same treatment if it ever matters.
