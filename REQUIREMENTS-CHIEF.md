# Module 05: Chief — requirements traceability

Specification received 2026-12-05. First assessed against the code as at commit `eedfd9e`
(Councillor Phase C); statuses updated after Phases A and B.

**Status key** — `Done`: works, and I have exercised it or it was verified in an earlier
slice. `Partial`: something real is there but the requirement is not met as written; the gap
is stated. `Missing`: nothing in the codebase serves it.

96 requirements, numbered in the order given.

| | Count | Share |
| --- | --- | --- |
| Done | 30 | 31% |
| Partial | 22 | 23% |
| Missing | 44 | 46% |

Was 9 / 30 / 57 when this was first assessed, and 24 / 26 / 46 after Phases A and B. Three
slices:

- **A and B**, together: the chief's own record (contact details, the recognition reference
  and authority, a unique ID number, a way to correct a record at all) and then standing,
  succession and history.
- **C**: the leadership position — vacating it, filling it, its own history — and the
  jurisdiction read that hangs off it. Phase C also corrected two things A and B got wrong:
  requirement 70 was claimed on the strength of a change to the *person* while the council
  went on naming its departed leader, and `TermExpired` was missing from the set of statuses
  that end a term.

**`ChiefService` has already had a pass**, unlike the services in the last three modules. It
validates through `PersonValidation`, refuses a duplicate ID number, records the signed-in
actor on create, update and deactivate, and deactivates rather than deleting. I drafted this
assessment expecting the defects found everywhere else and had to correct it: the usual
`"System"` actor, the no-op soft delete and the missing validation are all absent here. What
it does not have is cancellation tokens, a unique index behind the duplicate check, any
search, and any history.

---

## Read this before the table

This is the largest specification so far and the most misleading to count. Three things are
worth saying plainly.

**1. A large part of it is not the Chief module.** Requirements 39–44 are the plot approval
workflow (Module 01). 45–49 are dispute resolution. 50–52 are the levy module. 53–57 are a
meeting register — **the third module to ask for one**. 58–62 overlap Module 04's referred
matters almost exactly. Counted honestly, about 35 of these 96 belong somewhere else and will
be built once for everybody or built three times badly.

**2. A large part of what is left is already reachable**, because the jurisdiction chain
exists. `TraditionalCouncil.ChiefId` is a unique foreign key, villages hang off the council,
`VillageSection` and `HeadmanJurisdiction` hang off villages, and `Headsman.ChiefId` points
back. So "the villages, sections and headmen under a chief" is a set of queries over
relationships that are already there — not new structure. That makes requirements 20–25, 28
and 32 much cheaper than their count suggests.

**3. The status-and-history work is a pattern we have just built twice.** Requirements 26,
27, 67–70 and 74–76 are the same shape as Councillor Phase C: a change table, a status with a
required reason and an effective date, history that is appended and never edited. That came
in at roughly one slice for councillors and should again.

What is genuinely new and genuinely Chief: succession (71–73), delegation (34–37), leadership
levels and higher authority (11, 12), and the signature control (63–65).

---

## The chief's record

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 1 | Register a recognised Chief | **Done** | `AddChiefAsync` validates through `PersonValidation` and records the signed-in actor, and the database now enforces the rule: `IX_Chief_TenantId_IDNumber_Active`, unique and filtered on `IsActive = 1 AND IDNumber IS NOT NULL`. Two concurrent registrations can no longer both pass. |
| 2 | Associate an existing community member with a Chief | **Missing** | No link between `Chief` and `CommunityMember`. |
| 3 | Prevent duplication of personal information | **Missing** | Follows from 2. A chief who is also a resident is typed in twice today. |
| 4 | Personal and contact information | **Done** | `ContactNumber` and `Email` are now on the entity, the registration form and the edit form. They had been added to the view model in this slice but written by nothing, which would have been worse than absent. The residential address is requirement 9 and still missing. |
| 5 | Identification number | **Done** | `IDNumber`, held to the `PersonValidation` rules and now uniquely indexed across serving leaders. A leader who has left office does not hold the number hostage — the index is filtered on `IsActive`, so the same person can be registered again, and that is covered by a test. |
| 6 | Photograph | **Missing** | `ImageUpload.SaveAsync` is the checked helper to use. |
| 7 | Official traditional title | **Done** | `eTitle` carries Chief, Kgoshi, Inkosi, Kgoshigadi, Inkhosi and Regent among others. |
| 8 | Royal house or lineage | **Done** | `ClanName` and `Lineage`, both captured on the form. `Lineage` is now `nvarchar(500)` rather than `nvarchar(max)`, with a migration guard that refuses to run rather than truncate. |
| 9 | Residential address and official place of administration | **Missing** | No address. `Address` exists, and the council's `TraditionalCouncilOffice` is the natural "place of administration". |
| 10 | Associate a Chief with a Traditional Council | **Done** | `TraditionalCouncil.ChiefId`, uniquely indexed — one chief per council, settled in Module 02 Phase B. |
| 11 | Distinguish levels of traditional leadership | **Partial** | `eTitle` implies a level by title, which is not the same thing. There is no explicit rank, so nothing can order or compare them. |
| 12 | Associate with a senior traditional leader or higher authority | **Missing** | No self-reference on `Chief`. A king or paramount chief above a senior traditional leader cannot be expressed. |
| 13 | Recognition date and official recognition reference | **Done** | `RecognitionDate`, `IsGovernmentRecognized` and now `RecognitionReference`, the same shape as the council field from Module 02 Phase B. |
| 14 | Authority responsible for recognising the Chief | **Done** | `RecognisedBy`. |
| 15 | Commencement date of leadership | **Done** | `InstalledDate`. |
| 16 | Upload recognition certificates and supporting documents | **Missing** | `PlotDocument` is the pattern to copy. |
| 17 | Appointments without a predetermined expiry | **Done** | There is no end date on `Chief`, so an open-ended appointment is the default — satisfied by absence, and worth keeping deliberately when 18 and 19 are built. |
| 18 | Acting, temporary and regent arrangements | **Partial** | `eAppointmentStatus.Acting` exists and nothing sets it; `eTitle.Regent` exists. Neither records who is being stood in for, or until when. |
| 19 | Commencement and expiry of temporary arrangements | **Missing** | Follows from 18. |

## Jurisdiction

The cheapest group in the module: the relationships are in place, the queries are not. Built
in Phase C, and it was as cheap as this said — a projection over `Chief` → `TraditionalCouncil`
→ `Village` → `VillageSection` and `Headsman` → `HeadmanJurisdiction`, with no new structure
except the leadership history the position needed anyway.

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 20 | Define the geographical jurisdiction of a Chief | **Partial** | Now read and shown from the leader's own side: the council they hold, its villages, and each village's sections and traditional wards. Still partial because there is no *boundary* — the jurisdiction is a set of named places, not geometry, so nothing can answer whether a point falls inside it. |
| 21 | Oversee multiple villages | **Done** | Through the council: `TraditionalCouncil.Villages`. |
| 22 | Oversee multiple traditional wards and sections | **Done** | Counted and listed per village on the leader's screen, with traditional wards distinguished from plain sections. |
| 23 | Oversee multiple headmen and headwomen | **Done** | `Chief.Headmen`, and `Headsman.ChiefId`. |
| 24 | Jurisdiction over villages without appointed headmen | **Done** | The jurisdiction read names them and the screen flags them in a warning. An unattended village used to be indistinguishable from an attended one. |
| 25 | Identify all headmen reporting to a Chief | **Done** | Read from the leader's side, each with the villages they hold a jurisdiction in. A headman holding two sections of one village counts once in that village, which has a test of its own. |
| 26 | Prevent conflicting active leadership assignments for a position | **Done** | `InstallLeaderAsync` refuses an occupied seat and says to end the incumbent's term first — the only order that leaves a record of their leaving. Behind it, a unique index filtered on occupied seats, so two concurrent installations cannot both pass. **My first assessment of this row was wrong**: the council has a single `ChiefId` column, so two chiefs for one council was never possible. The real conflict was the opposite one — the seat could not be released at all. |
| 27 | Maintain historical records of jurisdiction changes | **Done** | `CouncilLeadershipChange`, append-only, hanging off the position rather than the person: vacated, installed or handover, each with its reason and effective date. |
| 28 | Chief views villages, wards and sections in their jurisdiction | **Partial** | The screen exists now. Partial for one reason only: it is not scoped to the signed-in chief, so anyone with the page sees any leader's jurisdiction. That is 80/93/94 below. |
| 29 | Chief views community members in their jurisdiction | **Partial** | Reachable through village; no screen, and no scoping to the signed-in chief. |
| 30 | Chief views families and households | **Partial** | Same. |
| 31 | Chief views plots | **Partial** | Same. |
| 32 | Chief views headmen under their leadership | **Partial** | Same: the screen reads them and names their villages; nothing scopes it to the signed-in leader. |

**On 28–32**: each is a query that exists in some form elsewhere. What none of them has is the
part that matters — *scoping to the signed-in chief*. That is requirement 80/93/94, below,
and it is the same row-level authorisation gap recorded against Module 01's 91, Module 02's
43 and Module 04's 47. **One piece of work closes all of them.** Until it exists, "the chief
views X in their jurisdiction" means "anyone with the page can see X".

Phase C built the screens for 28 and 32 and left both Partial for exactly that reason. The
jurisdiction view is correct and complete; it is simply not anyone's in particular.

## Delegation and recommendations

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 33 | Record recommendations on recognising headmen | **Missing** | |
| 34 | Assign administrative responsibilities to headmen | **Missing** | |
| 35 | Delegate responsibilities to authorised individuals | **Missing** | |
| 36 | Commencement and expiry of delegated responsibilities | **Missing** | |
| 37 | Revoke delegated responsibilities | **Missing** | |
| 38 | Review recommendations submitted by headmen | **Missing** | |

Delegation (34–37) is a coherent, self-contained piece: a delegation with a holder, a scope, a
start, an end and a revocation. It is also the thing requirement 81 depends on.

## Approvals, disputes, levies — other modules

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 39 | Review plot applications | **Missing** | There is no plot *application* at all — plots are created directly. This is Module 01's allocation workflow, not a chief feature. |
| 40 | Approve or decline plot applications | **Missing** | As above. `YardBurialApproval` is the nearest precedent for an approval workflow and is the shape to copy. |
| 41 | Review allocation, transfer and succession requests | **Partial** | `PlotTransaction` and `PlotHistory` record transfers that have happened; there is no request to review before they do. |
| 42 | Approve or decline plot-related requests | **Missing** | |
| 43 | Request additional information before deciding | **Missing** | |
| 44 | Require a reason when declining | **Missing** | The yard burial approval already does exactly this and is the precedent. |
| 45 | View disputes in the jurisdiction | **Partial** | `Dispute` and `Hearing` exist. No jurisdiction scoping, no chief-facing view. |
| 46 | Review disputes escalated by headmen | **Missing** | There is no escalation path. |
| 47 | Assign disputes for resolution | **Missing** | |
| 48 | Participate in dispute resolution proceedings | **Missing** | |
| 49 | Capture decisions, recommendations and outcomes | **Partial** | `Dispute.Verdict`, `DisciplinaryAction` and `Notes` hold an outcome. No recommendation, no participants. |
| 50 | View levies, fees and charges in the jurisdiction | **Partial** | `Levy`, `CommunityMemberLevy` and `Payment` exist. No chief-facing view, no scoping. |
| 51 | Consolidated collection and outstanding balance reports | **Missing** | |
| 52 | Review levy exemption and adjustment requests | **Missing** | No exemption concept. |

## Meetings, projects and engagements

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 53 | Convene meetings with headmen, council members and community | **Missing** | |
| 54 | Communicate announcements to communities | **Missing** | The notification pipeline is dead — senders registered and unused, a handler subscribed to an event nothing publishes. It needs repair before anything is built on it. |
| 55 | Capture agendas, attendance, minutes and resolutions | **Missing** | **Third module to ask for this**, after Module 02 Phase E and Module 04. Build once. |
| 56 | Assign responsibilities arising from meetings | **Missing** | Same action entity as Module 04's requirement 41. |
| 57 | Monitor progress of assigned responsibilities | **Missing** | |
| 58 | View community development projects in the jurisdiction | **Partial** | `Project` exists. No jurisdiction scoping, no chief-facing view. |
| 59 | Identify and record development priorities | **Missing** | |
| 60 | View service delivery concerns | **Missing** | This is Module 04's referred-matter tracker (35–43 there) seen from the other side. One tracker serves both. |
| 61 | Engage with municipal councillors and stakeholders | **Missing** | Same. |
| 62 | Maintain records of engagements with external stakeholders | **Missing** | Same. |

## Documents and signature

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 63 | Review and authorise official Traditional Council documents | **Missing** | |
| 64 | Associate name, title and authorised signature with documents | **Missing** | |
| 65 | Prevent unauthorised use of the signature and credentials | **Missing** | **See the note below — I would not build this as written.** |

## Changes, succession and history

The group that maps most directly onto work already done.

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 66 | Update personal and contact information | **Done** | `UpdateChiefAsync` validates, records the actor — and now has a caller. It had none anywhere in the application and there was no edit form, so a registered leader could not be corrected at all. There is an edit form on the register, and contact information to put in it. |
| 67 | Record changes to official title or leadership status | **Done** | `ChiefChange`, append-only, with `eChiefChangeType.Status` and `.Title`. A status change goes through `SetStatusAsync`; a title change is recorded by the edit path. |
| 68 | Record retirement, resignation, suspension, removal or death | **Done** | `SetStatusAsync`. Anything that ends the term of office **requires a reason** — a traditional leadership removal is more likely than most to be questioned later. A suspension does not require one, because it does not end the term. |
| 69 | Effective date and supporting documentation for leadership changes | **Partial** | The effective date is there, separate from when the clerk typed it. Supporting documents are not — that is the same document-upload gap as 16 and 72. |
| 70 | Record a vacant leadership position | **Done** | **This was only half true when Phase B claimed it.** Ending a term cleared `IsActive` on the person, but `TraditionalCouncil.ChiefId` was required, so the council went on naming its departed leader — who therefore kept the entire jurisdiction. Phase C makes the column nullable, vacates the seat when a term ends, and shows every vacancy on the register. A vacancy is still the absence of a serving leader rather than a flag, but now the position itself knows about it. |
| 71 | Record the recognised successor | **Done** | `ChiefSuccession`. The position is the council, not the person, so a succession survives the leader who held it. |
| 72 | Succession information and supporting documentation | **Partial** | The basis of claim, the proposing and recognition dates, the recognising authority and free-text notes are all recorded. Documents are not. |
| 73 | Distinguish a proposed successor from a recognised Chief | **Done** | A successor is recorded as `Proposed` and nothing posted to the form can change that — the service forces it as well as `[BindNever]`. Recognition is a separate, deliberate step that names the recognising authority. One pending proposal per position: two competing names are a dispute, and the register says so. |
| 74 | Complete leadership and succession history of a position | **Done** | `CouncilLeadershipChange` is the missing half this row named when it was first assessed. A position's history now reads newest first, naming who left, who arrived, why and when, alongside its proposed and recognised successions. |
| 75 | Retain historical records of previous Chiefs and jurisdictions | **Done** | A leader who leaves office is deactivated, never removed, and their changes are never edited. They are visible under `Former`. |
| 76 | Leadership statuses incl. Pending Recognition | **Done** | `eAppointmentStatus.PendingRecognition` appended at the end of the enum, so no stored ordinal moves. It does not end the term of office: it is a leader already serving while the province has yet to issue recognition. |
| 91 | Prevent permanent deletion of historical leadership records | **Done** | `DeleteChiefAsync` is a deactivation: it clears `IsActive`, records the actor and saves. Nothing is removed. Unlike several other services, this one does not call the repository soft delete whose only mutation is commented out. |

## Access control

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 77 | Create a system user account for a Chief | **Partial** | `UserAccount` and registration exist; nothing links a chief to one. |
| 78 | Assign roles and permissions | **Partial** | `Role`, `RolePermission` and `ControllerAction` work. No chief role. |
| 79 | Distinguish leadership authority from system administration | **Partial** | `eRole` has both Chief and Admin, so the distinction exists in name. Nothing enforces it. |
| 80 | Prevent a Chief acting outside their jurisdiction or authority | **Missing** | Row-level authorisation. |
| 81 | Prevent expired or revoked delegated permissions being used | **Missing** | Depends on 35–37. |
| 82 | Restrict leadership permissions when a Chief ceases to hold office | **Missing** | Depends on 68 and 77. |
| 83 | Preserve other valid roles when the appointment ends | **Missing** | Worth noting as a genuine subtlety: revoking "chief" must not revoke "community member". |
| 92 | Prevent unauthorised changes to recognition, jurisdiction and status | **Missing** | Endpoint permissions only. |
| 93 | Prevent unauthorised access to confidential leadership information | **Missing** | Row-level authorisation. |
| 94 | Prevent a Chief accessing another Traditional Council's records | **Partial** | The first sentence of this row used to say tenant isolation already did this, which was wrong: a tenant holds several councils, so it separated customers and not councils. Phase H built the real confinement, and it now reaches this module's neighbours — the council itself, its villages, their sections and the people living in them — so a chief confined to a council can no longer read another council's places or residents. `Chief` and `Headman` themselves are **not** in it: a council points at its chief (`TraditionalCouncil.ChiefId`) rather than the other way round, so there is no council column on the row for a query filter to read, and a succession record deliberately spans the gap between two councils' claims. Scoping them is its own decision, not a line in a dictionary. |

## Search, listing and reporting

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 84 | Search by name, title or jurisdiction | **Done** | `GetAllChiefsAsync` matches name, surname, ID number and clan **in the database**, not over a materialised list. Title is a filter of its own. Jurisdiction is requirement 85. |
| 85 | Filter by status, jurisdiction and leadership type | **Partial** | Status and title filter, and both carry in the query string so a filtered register can be bookmarked. Jurisdiction does not — a chief has no jurisdiction of their own, it is the council's villages, so this needs a join through `TraditionalCouncil`. |
| 86 | View current and former Chiefs | **Done** | Serving leaders by default; former leaders on request, badged as such. A register that mixes them cannot answer who holds the position today. |
| 87 | Consolidated Chief profile | **Partial** | `TraditionalLeaderDetails` exists. How much it shows, and whether it covers jurisdiction, subordinates and documents, is Phase-level work. |
| 88 | Chief dashboard | **Missing** | Depends on nearly everything above. Last, not first. |
| 89 | Generate and export reports for the jurisdiction | **Missing** | Waits on the PDF library decision. |
| 90 | Generate and export a traditional leadership register | **Missing** | Same. |
| 95 | Complete audit trail of significant activities | **Partial** | Actor and timestamp for create and last-modify. No record of what changed or what it was before - closed by Phase B's change table. |
| 96 | Record who performed each activity and when | **Done** | `GetActor()` is used on create, update and deactivate, so the signed-in user is recorded rather than `"System"`. |

---

## What I would push back on

- **55 (meetings)** — the third module to ask. Building a chief-only meeting register means
  building it three times and reconciling them. It should be one subsystem, specified once.
- **60, 61, 62 (service delivery and stakeholder engagement)** — this is Module 04's referred
  matter tracker viewed from the chief's side. One tracker, two views.
- **39–44 (plot applications)** — there is no plot application in the system; plots are
  created directly. This is Module 01's allocation workflow and should be built there, with
  the chief as one approver. `YardBurialApproval` already shows the shape, including the
  required decline reason that requirement 44 asks for.
- **65 (prevent unauthorised use of the Chief's signature)** — I would not build this as
  written, and not because it is hard. A stored signature image that the system applies to
  documents is a forgery risk the moment anyone can reach it, and "prevent unauthorised use"
  in an application that has no row-level authorisation yet is a promise the system cannot
  keep. If the council wants signed documents, the honest options are a real digital
  signature over the document, or printing for wet signature. Worth a conversation before
  any of it is built.
- **88 (dashboard)** — not an objection, a sequencing point: it reads from the plot, levy,
  dispute and project work. Build it when there is something to put on it.

## Proposed build order

| Phase | Covers | Reqs | Why here |
| --- | --- | --- | --- |
| **A. The chief's record** | Contact details, recognition reference and recognising authority, the unique index behind the duplicate check, cancellation tokens, search and filters, a list showing current and former | 1, 4, 5, 13, 14, 84, 85, 86 | **Start here**, but it is a smaller phase than the councillor's was, because the service is already in good order. What is missing is the contact information, the recognition reference, the index behind the duplicate check, and any way to search. |
| **B. Status, succession and history** | A change table, status with a reason and an effective date, Pending Recognition, vacancy, successors, leadership history | 26, 67, 68, 69, 70, 71, 72, 73, 74, 75, 76, 91 | The Councillor Phase C pattern, applied again. The largest closable group in the module. |
| **C. Jurisdiction views** | The chief's villages, sections, headmen, members, families and plots — read from the existing chain | 20, 22, 24, 25, 28, 29, 30, 31, 32 | Cheap: the relationships exist. Honest caveat — until Phase F these are visible to anyone who can reach the page. |
| **D. Identity and documents** | Community member link, photograph, addresses, recognition certificates, consolidated profile | 2, 3, 6, 9, 16, 87 | `PlotDocument` and `ImageUpload` are the patterns. |
| **E. Leadership structure** | Explicit leadership level, higher authority, acting and regent arrangements with dates | 11, 12, 18, 19 | Small, and 12 needs a decision: a self-reference on `Chief`, or a separate authority entity. |
| **F. Row-level authorisation** | Scoping what a chief can read and approve | 29–32 properly, 80, 92, 93, 94 | **Shared with Module 01's 91, Module 02's 43 and Module 04's 47.** One piece of work; it gets more expensive every module that passes. |
| **G. Delegation** | Delegations with scope, dates and revocation | 33, 34, 35, 36, 37, 38, 81 | Self-contained, and 81 depends on it. |
| **H. Access control** | Chief user accounts, a chief role, revocation on leaving office that preserves other roles | 77, 78, 79, 82, 83 | After B and F. |
| **I. Other modules' work** | Plot applications, disputes, levies, meetings, referrals, projects | 39–62 | Build in their own modules. |
| **J. Documents, reporting, dashboard** | Document authorisation, exports, the dashboard | 63, 64, 65, 88, 89, 90 | Last. 65 needs the conversation above; 89 and 90 wait on the PDF decision. |

### Recommendation

**Phase B — status, succession and history.** Not Phase A, and that is a change from the last
two modules.

The reason is that `ChiefService` has already been through a pass, so Phase A is mostly a
short list of missing fields: contact details, a recognition reference, the unique index, and
search. Worth doing, but it is the smaller and less valuable half.

Phase B is the larger one, and the pattern is already proven — `CouncillorChange`,
`SetStatusAsync` with a required reason and an effective date, history that is appended and
never edited. Twelve requirements close, including succession, which is the thing a
traditional leadership register exists for and the only part of this module with no
equivalent anywhere else in the system.

If you would rather have the visible thing, **Phase C** is tempting: the jurisdiction views
are nearly free because the chain already exists. My hesitation is that their value depends
on Phase F — until row-level authorisation exists, "the chief views their jurisdiction" means
anyone who can reach the page sees it.

I would take **A and B together** if you want one slice: A is small enough that it does not
really stand alone any more.
