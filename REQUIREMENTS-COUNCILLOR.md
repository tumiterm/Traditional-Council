# Module 04: Councillor — requirements traceability

Specification received 2026-12-02. Assessed against the code as at commit `2ee8024`
(InitialSetup pass), with Municipality and Ward hardened the day before.

**Status key** — `Done`: works, and I have exercised it or it was verified in an earlier
slice. `Partial`: something real is there but the requirement is not met as written; the gap
is stated. `Missing`: nothing in the codebase serves it.

57 requirements, numbered in the order given.

**Last updated** after Phase C, status and history, which closed requirements 12, 23, 24, 25,
26, 27, 28, 29, 30, 31 and 55 — together with the two items Phase B had left. Phase B closed
9, 10, 19 and 21; Phase A closed 1, 3, 4, 20, 22 and 51. At the assessment it was 4 done,
16 partial, 37 missing.

| | Count | Share |
| --- | --- | --- |
| Done | 25 | 44% |
| Partial | 8 | 14% |
| Missing | 24 | 42% |

**Everything remaining is one of the three things I flagged at assessment as not belonging to
this module**: the meeting register (33, 34), the service-delivery case tracker (35–43, 54),
and row-level authorisation (47) — plus access control (44, 45, 48), documents and identity
(2, 5, 6, 14), the ward-to-village map (15, 16, 18), and reporting (52, 53).

**The structural question is settled.** `Councillor` and `CouncillorWard` are shared across
tenants; `TraditionalCouncilMunicipalWard` is tenant-scoped and decides which councillors a
council sees. The existing `Ward` entity already *was* the shared `MunicipalWard` in that
design, so no second entity was added.

This is the thinnest module assessed so far. The reason is worth stating plainly: **about
half of these requirements are not councillor features at all.** Requirements 33 to 43 are a
meeting register and a service-delivery case tracker — two subsystems that happen to involve
councillors. Requirements 15, 16 and 18 need a municipal-ward-to-village map that does not
exist. What is genuinely "councillor" — the person, their term, their ward, their status and
their history — is about twenty requirements, and most of that is reachable.

---

## What exists today

`Councillor` is one entity, one service with three methods, one controller action, and
**no views whatsoever**. Specifically:

- `GetAllCouncillorsAsync` is `throw new NotImplementedException()`, so **there is no way to
  list councillors** — which takes out requirements 49 to 53 on its own.
- `GetCouncillorByIdAsync` throws for an empty id and throws again for a councillor that is
  not there, so a missing record is a 500.
- There is no update method and no status change.
- `AddCouncillorAsync` queries through `_context.Ward` to check for a duplicate councillor —
  the wrong repository, the same mistake `WardService` made with `ServiceProvider`. It
  assigns `Municipality` from the posted view model, records `"System"` as the actor, and
  rethrows as a bare `Exception`.
- `ForcedWardFK` is a **non-nullable Guid with no foreign key and no navigation property**.
  Nothing constrains it: it can hold a ward from another municipality, or a value that is not
  a ward at all. Being non-nullable, it is also what blocks requirement 10.

The modal on `Configurations/InitialSetup` only began working at all in the previous slice —
it submitted by GET against an action with no verb attribute.

---

## Personal details and identity

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 1 | Register a new councillor | **Done** | Validated, duplicate-checked against a filtered unique index, the municipality no longer over-posted, and the actor recorded. *Phase A.* |
| 2 | Associate an existing community member with a councillor | **Missing** | No link between `Councillor` and `CommunityMember`. A councillor is typed in twice if they are also a resident. |
| 3 | Personal and contact information | **Done** | Field lengths on every string, and the email and phone number are format-checked. They were `nvarchar(max)` with nothing validating them. *Phase A.* |
| 4 | Identification number | **Done** | Held to the same `PersonValidation` rules as chiefs and headmen - a South African ID is structurally checked, a passport is accepted when flagged as one. Backed by a filtered unique index. *Phase A.* |
| 5 | Residential and official office addresses | **Missing** | No address of any kind. The `Address` entity is there to reuse, and a councillor needs two, which means a join or two foreign keys. |
| 6 | Photograph | **Missing** | No photo column. `ImageUpload.SaveAsync` is the checked helper to use. |

## Office, jurisdiction and term

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 7 | Distinguish Ward and PR Councillors | **Done** | `eCouncillorType`. |
| 8 | Associate with province, district municipality and local or metropolitan municipality | **Partial** | `MunicipalityId` is a real foreign key, and the municipality carries `Province`, `DistrictName` and a `Category` that includes Metropolitan — so the chain exists. Nothing surfaces it, and nothing stops a councillor being attached to a district municipality where a local one is meant. |
| 9 | Associate a Ward Councillor with a municipal electoral ward | **Done** | `CouncillorWard`, a real relationship with effective dates. The ward must exist and be in the councillor's own municipality. *Phase B.* |
| 10 | Register a PR Councillor without a ward | **Done** | A PR councillor holds no ward, and naming one is refused rather than ignored. *Phase B.* |
| 11 | Political party or independent status | **Partial** | `PartyAffiliation` is a free string of unlimited length. "Independent" is a status, not a party, and nothing distinguishes it. |
| 12 | Election or appointment date | **Done** | `ElectionDate`, separate from `TermStartDate`. *Phase C.* |
| 13 | Term commencement and expected expiry | **Done** | `TermStartDate` and a nullable `TermEndDate`. |
| 14 | Supporting documentation for election or appointment | **Missing** | `PlotDocument` is the pattern to copy — it already pairs a file path with a document type and an uploader. |

## Wards, villages and geography

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 15 | Associate municipal wards with multiple villages and sections | **Missing** | There is no relationship at all between `Ward` and `Village` or `VillageSection`. This is the piece everything geographical in this module stands on. |
| 16 | Villages falling within more than one municipal electoral ward | **Missing** | Same join as 15, and it has to be many-to-many in both directions — a ward covers several villages, and a village can be split across wards. |
| 17 | Distinguish municipal electoral wards from traditional wards | **Done** | Settled in Module 02 Phase A. `Ward` hangs off `Municipality`; a traditional ward is a `VillageSection` with `eVillageSectionType.TraditionalWard`. The jurisdiction screen says so on screen, because the application now has both. |
| 18 | Identify the Ward Councillor responsible for a geographical area | **Missing** | Needs 15 and 16 first, then a lookup from village or section to ward to councillor. |
| 19 | A Ward Councillor representing communities under different Traditional Councils | **Done** | `Councillor` and `CouncillorWard` are shared; `TraditionalCouncilMunicipalWard` decides what each council sees. *Verified: two councils declared the same ward and the councillor record stayed single.* *Phase B.* **Corrected in Phase H:** that declaration table was only tenant-scoped, and a tenant holds several councils, so the derivation read every declaration in the tenant and every council saw every councillor - the opposite of what the service's own comment claimed. The declarations are now council-scoped, so the sharing is deliberate (one councillor, one record) while the visibility is each council's own. |

## Integrity

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 20 | Prevent duplicate active councillor records | **Done** | `IX_Councillor_TenantId_IdNumber_Active`, unique, filtered on `IsActive = 1`. Filtered on purpose: the requirement forbids duplicate *active* records, not a second term, and a plain unique index would wrongly forbid the latter. *Phase A.* |
| 21 | Prevent conflicting substantive Ward Councillor appointments in the same ward | **Done** | `IX_CouncillorWard_WardId_CurrentSubstantive`, unique, filtered on current, substantive and active - so an acting councillor does not collide with the officeholder. *Phase B.* |
| 55 | Prevent permanent deletion of historical councillor records | **Done** | Deliberate now rather than accidental: the service only ever appends, and a departure changes a flag. *Phase C.* |

## Term changes and history

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 22 | Update personal and contact information | **Done** | `UpdateCouncillorAsync` and an edit form on the new list screen. The appointment status is deliberately not editable here - that is Phase C. *Phase A.* |
| 23 | Record changes to ward assignment | **Done** | A ward change ends the previous assignment, and both appear in the history view. *Phase C.* |
| 24 | Record changes to political affiliation | **Done** | `CouncillorChange` records the move, with "Independent" named rather than left blank. *Phase C.* |
| 25 | Record re-election or replacement | **Done** | A departure frees the ward and the replacement is a new assignment; both sit in the history. *Phase C.* |
| 26 | Record temporary or acting representation | **Done** | `Acting` is settable, and a non-substantive assignment is outside the one-per-ward index so it can run alongside the officeholder. *Phase C.* |
| 27 | Record vacancies within municipal electoral wards | **Done** | A vacancy is the absence of a current substantive councillor: leaving office ends the assignment, and the declared-ward list reports the count. *Phase C.* |
| 28 | Record resignation, removal, suspension, retirement or death | **Done** | `SetStatusAsync`, with a required reason for anything that ends office, an effective date and the actor. *Phase C.* |
| 29 | Maintain statuses: Active, Suspended, Resigned, Term Expired, Removed, Deceased | **Done** | `TermExpired` added and **derived** from `TermEndDate`, without overwriting a recorded departure. *Phase C.* |
| 30 | Retain historical records of previous councillors for a ward | **Done** | Ended assignments stay, so a ward's past holders are on record. *Phase C.* |
| 31 | View complete term of office and representation history | **Done** | `GetHistoryAsync` merges status and party changes with ward assignments into one chronology, shown per councillor. *Phase C.* |
| 56 | Complete audit trail of significant activities | **Partial** | Create and last-modify columns only. No record of what changed or what it was before — the same gap as Module 02 requirement 45. |
| 57 | Record who performed each activity and when | **Partial** | The create and update paths now record the signed-in user instead of `"System"`. Still only the last change, not a history. *Phase A.* |

## Engagement, referrals and reporting

These are the requirements I would not build as part of this module.

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 32 | Communicate with councillors | **Missing** | The notification pipeline is dead: senders are registered and unused, and a handler subscribes to an event nothing publishes. Recorded in an earlier slice; it needs its own repair before anything is built on it. |
| 33 | Record meetings held with councillors | **Missing** | **Same subsystem as Module 02 Phase E**, which wants council meetings, agendas, attendance, minutes and resolutions. Build it once, for both. |
| 34 | Capture agendas, minutes, resolutions and agreed actions | **Missing** | As above. |
| 35 | Refer community concerns and service delivery matters | **Missing** | Requirements 35 to 43 together are a **case tracker**: a referred matter with a category, a status, a responsible councillor, a location, attachments, responses and actions. That is its own module with its own entity, workflow and screens — not a field on a councillor. |
| 36 | Associate referred matters with a village, ward or section | **Missing** | Needs 15 as well. |
| 37 | Category of a referred matter | **Missing** | A new enum; the specification names Water, Electricity, Roads, Sanitation, Housing and Infrastructure. |
| 38 | Track the status of referred matters | **Missing** | |
| 39 | Capture responses and feedback from councillors | **Missing** | |
| 40 | Upload supporting documentation for referred matters | **Missing** | |
| 41 | Track commitments and actions | **Missing** | Overlaps the "agreed actions" of 34. One action entity should serve both. |
| 42 | Associate councillors with community development projects | **Missing** | `Project` exists; this is a join table and is one of the cheaper items here. |
| 43 | View outstanding and resolved matters for a councillor | **Missing** | Reports on 35 to 41. |
| 54 | Reports on service delivery matters referred to councillors | **Missing** | Same. |

## Access control

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 44 | Create a system user account for a councillor | **Partial** | `UserAccount` and registration exist; nothing links a councillor to one. |
| 45 | Assign appropriate system permissions | **Partial** | `Role`, `RolePermission` and `ControllerAction` exist and work; there is no councillor role. |
| 46 | Must not automatically grant traditional leadership or administration permissions | **Done** | Nothing grants anything automatically — satisfied by absence, and worth keeping that way deliberately when 44 and 45 are built. |
| 47 | Prevent councillors accessing unauthorised member, plot and financial information | **Missing** | There is **no row-level authorisation anywhere in the application**. Endpoint permissions only. Identical to Module 02 requirement 43 and Module 01 requirement 91 — one piece of work serves all three. |
| 48 | Restrict appointment-dependent permissions when a term ends | **Missing** | Depends on 29's Term Expired and on 44. |

## Search, listing and export

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 49 | Search by name, municipality or ward | **Partial** | Search over name, surname, ID number and party, and a municipality filter, all applied in the database. **Ward is not searchable** because a ward assignment is not yet a real relationship - that is Phase B. *Phase A.* |
| 50 | Filter by municipality, ward, type, affiliation and status | **Partial** | Municipality, type and status filter; affiliation is matched by the search. **Ward waits on Phase B.** *Phase A.* |
| 51 | View all current and former councillors | **Done** | Former councillors are left out by default and included on request. *Phase A.* |
| 52 | Consolidated councillor profile | **Missing** | There is no councillor view of any kind. |
| 53 | Generate and export councillor registers | **Missing** | Export depends on the PDF decision — IronPDF is to be replaced — and on a spreadsheet library for anything tabular. The existing list screens export CSV and JSON from the browser, which may be enough for a register. |

---

## One question that needs answering before Phase B

**Requirement 19 asks for something the tenancy model currently forbids.** A ward councillor
often represents an area covering more than one traditional council, and the requirement says
the system must allow that. But `Councillor` is tenant-scoped: the row belongs to one
council and the global query filter hides it from every other.

Three ways out, and I would not pick for you:

1. **Make `Councillor` shared geography**, like `Municipality` and `Ward` — exempt it from
   tenant isolation. Councillors are public officeholders and their names are public record,
   so this is defensible. The cost is the same one noted on `Municipality`: any council's
   user could then edit a councillor every other council relies on.
2. **Keep it tenant-scoped and accept duplication** — each council registers the councillor
   it deals with. Simple, and requirement 20's duplicate rule then only ever applies within
   a council. The cost is that the same person exists several times with no link between them.
3. **Split the record**: a shared councillor identity, plus a tenant-scoped relationship
   recording *this* council's dealings with them. Correct, and the most work.

My inclination is (1), because a councillor is a public officeholder in the same sense a
municipality is a public body, and because (2) makes requirements 30, 31 and 43 much harder —
history and referred matters would fragment across councils. But it turns on how your users
actually work, which you know and I do not.

## Requirements I would push back on

- **33 and 34 (meetings)** — not because they are wrong, but because they are the same
  subsystem as Module 02 Phase E. Building a councillor-only meeting register would mean
  building it twice and then reconciling the two.
- **35 to 43 and 54 (referred matters)** — this is a service-delivery case tracker, roughly
  the size of Module 02's whole governance phase. It should be its own module, specified in
  its own right, with the councillor as one participant. Bolting it onto the councillor
  record will produce something that only works for councillor referrals and has to be rebuilt
  the moment a matter is referred to anyone else.
- **32 (communication)** — blocked until the notification pipeline is repaired. Building on
  it now means building on something that has never delivered a message.
- **53 (export)** — pending the PDF library decision you have already flagged.

---

## Proposed build order

| Phase | Covers | Reqs | Why here |
| --- | --- | --- | --- |
| **A. The councillor record** — *done* | Field lengths, SA ID validation, the unique index behind the duplicate check, the actor on the audit columns, the over-posted municipality, `GetAllCouncillorsAsync`, a by-id read that does not throw, update, and a list screen with search and filters | 1, 3, 4, 20, 22, 49, 50, 51, 56, 57 | **Start here.** The service cannot list councillors at all, so nothing downstream can be seen or tested. Everything else in this module reads from a councillor record that currently cannot be corrected, listed or trusted. |
| **B. Ward and term** — *done* | `ForcedWardFK` replaced by `CouncillorWard`; ward required for Ward Councillors and forbidden for PR; the conflicting-appointment index; councillors made shared with visibility scoped by declared wards | 9, 10, 19, 21 | Completed in Phase C: the election date is now separate from the term start (12), and Term Expired is derived from the term end date (29). |
| **C. Status and history** — *done* | Status changes with a reason and a timestamp, acting appointments, a term/assignment history table, vacancies on the ward | 23, 24, 25, 26, 27, 28, 30, 31, 55 | The history table is what makes 30 and 31 possible; everything here writes to it. |
| **D. Identity and documents** | Community member link, residential and office addresses, photograph, election documents, consolidated profile screen | 2, 5, 6, 14, 52 | Cheap once A is done, and `PlotDocument` plus `ImageUpload` are the patterns. |
| **E. Municipal ward geography** | The ward-to-village-and-section map, many-to-many both ways, and the area-to-councillor lookup | 15, 16, 18 | Self-contained, and it unblocks 36 later. |
| **F. Access control** | Councillor user accounts, a councillor role, term-expiry revocation | 44, 45, 46, 48 | After C, because 48 depends on Term Expired. |
| **G. Row-level authorisation** | Scoping what a councillor can read | 47 | **Shared with Module 01's 91 and Module 02's 43.** One piece of work, and it gets more expensive the longer it waits. |
| **H. Meetings** | Meetings, agendas, minutes, resolutions, actions | 33, 34, 41 | **Build with Module 02 Phase E, not separately.** |
| **I. Referred matters** | The case tracker | 35–43, 54 | Its own module. Specify it before building it. |
| **J. Projects and export** | Councillor-to-project join; register export | 42, 53 | 42 is small. 53 waits on the library decision. |

### Recommendation

**Phase A.** Not because it is the most interesting, but because `GetAllCouncillorsAsync`
throwing `NotImplementedException` means you cannot see a councillor once registered —
there is no list, no profile, no search, and no way to correct a mistake. Ten requirements
close with it, it needs no decisions from you, and it makes everything after it testable.

Phase E is the other good candidate if you would rather have the geography first: it is
self-contained, it is the thing most clearly missing from the domain, and it unblocks 18 and
36. It just does not help you see a councillor.
