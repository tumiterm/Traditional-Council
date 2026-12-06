# Module 03: TraditionalCouncilMembers — requirements traceability

Specification received 2026-12-06. Assessed against the code as at commit `c5b1792`
(Chief Phase C).

**Status key** — `Done`: works, and I have exercised it or it was verified in an earlier
slice. `Partial`: something real is there but the requirement is not met as written; the gap
is stated. `Missing`: nothing in the codebase serves it.

77 requirements, numbered in the order given.

| | Count | Share |
| --- | --- | --- |
| Done | 5 | 6% |
| Partial | 17 | 22% |
| Missing | 55 | 71% |

---

## Read this before the table

**1. This is the least-built module so far.** Chief started at 9/30/57 of 96 and the
councillor at a similar place, but in both cases the service worked — it created, read,
updated and deactivated. Here, four of the five service methods are
`throw new NotImplementedException()`:

```
GetTraditionalCouncilMemberAsync      → NotImplementedException
GetAllTraditionalCouncilMembersAsync  → NotImplementedException
UpdateTraditionalCouncilMemberAsync   → NotImplementedException
DeleteTraditionalCouncilMemberAsync   → NotImplementedException
```

A registered council member cannot be read by id, listed, corrected or removed. The only
write is `CreateTraditionalCouncilMemberAsync`, and the controller
(`CouncilMembersController`) has exactly one action — the POST that calls it. No GET form,
no list, no details, no edit.

**2. The one guard the create path has is looking at the wrong table.**

```csharp
var exists = await _context.CouncilMembers.DoesEntityExistAsync<Domain.Entities.TraditionalCouncil>(
    tc => tc.Name == traditionalCouncilMemberViewModel.Name);

if (exists) return new ValidationResponse("council members with this name already exists");
```

The generic argument is `TraditionalCouncil`, not `TraditionalCouncilMembers`. It asks
whether a *council* exists whose **name** equals the **member's** name. Two consequences,
both real:

- A member whose name happens to match a council's name is refused, with a message saying a
  member of that name already exists. It does not.
- Two identical members both register. The check that purports to stop duplicates
  (requirement 21) has never been able to see a member record at all.

**3. A validation failure is a 500 page.**

```csharp
if (validationResponse.IsError)
    throw new InvalidOperationException(ValidationHelper.DisplayValidationResponse(validationResponse));
```

The controller also never checks `ModelState`. So the one error the module can produce —
the misdirected duplicate message above — reaches the user as an unhandled exception.

**4. The create path assigns a whole entity from the posted view model.**

```csharp
CommunityMember = traditionalCouncilMemberViewModel.CommunityMember,
CommunityMemberId = traditionalCouncilMemberViewModel.CommunityMemberId,
```

`TraditionalCouncilMemberViewModel.CommunityMember` is a `CommunityMember` entity. A crafted
post that fills it sends a *new* community member into the graph alongside the appointment —
the same over-posting vector found on `TraditionalCouncilViewModel` in Module 02 and fixed
there by assigning field by field. `CreatedBy` and `ModifiedBy` are hardcoded `"System"`,
and the `catch` rethrows as `new Exception(ex.Message)`, which destroys the stack trace.
Nothing else is validated — not the council id, not the community member id, not the dates.

**5. The registration form is not in this module.** It lives in a modal inside
[GetTraditionalOffices.cshtml](ForekBase.Web/Views/TraditionalCouncilOffice/GetTraditionalOffices.cshtml:269)
— the Council Office page — and posts to `CouncilMembers/RegisterTraditionalCouncilMember`.
There is no `Views/CouncilMembers` folder at all. The only place a member is ever *read* is
[TraditionalCouncilDetail.cshtml](ForekBase.Web/Views/TraditionalCouncil/TraditionalCouncilDetail.cshtml:492),
which renders `Model.CouncilMembers` — the entity collection carried on the council view
model, loaded by the council's `includes` string, not by this module's service.

**6. On the Council Office, since you raised it.** `TraditionalCouncilOffice`
(`MasterData.Offices`) exists, belongs to a council, and has its own `Address` and
`ContactDetails`. Its service creates and reads; `UpdateOffice` and `DeleteOffice` also throw
`NotImplementedException`. What it does **not** have is any link to a member — so
requirement 25 (associate a member with an office) has both ends present and no join, and
requirement 26 (distinguish membership from *employment at* an office) has nothing to
distinguish, because no employment record exists anywhere in the system.

**7. The position enum is short, and an enum is not configurable.**

```csharp
public enum eTraditionalCouncilMemberPosition
{
    Member, Chairperson, DeputyChairperson, Secretary, Treasurer, Elder
}
```

The specification names Chairperson, Deputy Chairperson, Secretary, **Deputy Secretary**,
Treasurer and Ordinary Council Member. Deputy Secretary is absent. `Member` serves as
Ordinary Council Member; `Elder` is in the code and not in the specification. There are no
`[Display]` attributes, so the dropdown and the council detail page both read
"DeputyChairperson". And requirement 9 says *configure* — adding a position today needs a
code change and a deployment. See the decision below.

**8. Three large groups are other modules' work**, the same way Module 05's plot approvals
were: meeting attendance (55, 56, 57), task assignment (58, 59, 60), and documents, letters,
cards and exports (15, 16, 17, 53, 54, 68, 69). The meeting register is now wanted by four
modules. Exports still wait on the IronPDF replacement.

**9. One invented number, worth removing.** `TraditionalCouncilDetail.cshtml` draws a
"stability" bar from `Math.Min(100, (yearsActive * 2) + (membersCount * 1.5))`. That is not a
measurement of anything; it is presented to the user as though it were.

---

## Registration and the member's record

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 1 | Register a new Traditional Council member | **Partial** | A row is written and the form works, but see points 2, 3 and 4 above: the duplicate guard queries the wrong table, nothing is validated, the actor is `"System"`, and the one error path is a 500. |
| 2 | Appoint an existing registered community member | **Partial** | `CommunityMemberId` is on the entity and the form offers a dropdown of community members. Nothing checks the id refers to a real member, and the service also assigns the whole `CommunityMember` entity from the post. |
| 3 | Prevent unnecessary duplication of personal information | **Partial** | The link exists, and then the form captures `Name` again as free text beside it. Nothing derives the name from the community member, so the duplication the requirement forbids is what the form asks for. |
| 4 | Personal and contact information | **Partial** | `ContactDetails` is a navigation property on the entity. The create path never sets it and the form never collects it, so it is always null. |
| 5 | Identification number or alternative identification reference | **Missing** | Nothing on the member. `CommunityMember.IDNumber` is where it lives once 2 and 3 are honest, but there is no membership reference, and a member appointed without being a registered resident has nowhere to put either. |
| 6 | Residential address | **Partial** | `Address` is on the entity, never written, never collected. Same shape as 4. |
| 7 | Associate with village, section or ward | **Missing** | No village, section or ward on the member. `Village`, `VillageSection` and `Ward` all exist and are reachable from the council. |
| 8 | Assign a position to a council member | **Done** | `Position` is captured on the form and written. The one part of this module that works as specified. |
| 9 | Configure available council positions | **Partial** | The enum is missing Deputy Secretary, carries an `Elder` the specification does not name, has no display names, and is not configurable at all. See point 7 and the decision below. |
| 10 | Distinguish elected, appointed, designated and ex officio members | **Missing** | No appointment type. |
| 11 | Method through which the member was appointed or elected | **Missing** | No method field. |
| 12 | Appointment or election date | **Done** | `AppointmentDate`, captured and stored. Not validated — a date in 2099 passes. |
| 13 | Commencement and expiry dates of the term of office | **Done** | `TermStart` and `TermEnd`, both on the form. Nothing checks that the end follows the start, or that either sits near the appointment date. |
| 14 | Authority responsible for appointing or recognising the member | **Missing** | `Chief.RecognisedBy` and `TraditionalCouncil.RecognitionReference` are the fields to copy. |
| 15 | Appointment references and supporting documentation | **Missing** | The reference is a column; the documentation is document upload, which this system does not have yet (`PlotDocument` is the only pattern). |
| 16 | Upload a photograph | **Missing** | `ImageUpload.SaveAsync` is the checked helper. |
| 17 | Upload appointment letters, identification documents and other documentation | **Missing** | Follows 15. |
| 18 | Assign multiple responsibilities | **Missing** | `Notes`, a free-text column, is not this. |
| 19 | Assign multiple positions where permitted | **Missing** | One `Position` column per member. Two positions means two rows, which collides with 21. |
| 20 | Prevent conflicting appointments to single-occupant positions | **Missing** | Nothing stops three chairpersons on one council. No index, no check. The filtered unique index used for `TraditionalCouncil.ChiefId` in Chief Phase C is the pattern. |
| 21 | Prevent duplicate active membership records for the same individual | **Missing** | This is what the misdirected check in point 2 was meant to be. |

## Committees, offices and what a member is not

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 22 | Assign members to committees and subcommittees | **Missing** | No committee entity anywhere in the codebase — I searched for it. |
| 23 | Designate committee chairpersons and other committee positions | **Missing** | Follows 22. |
| 24 | Responsibilities associated with each council position | **Missing** | Follows 18. This is the position's responsibilities rather than the person's, so it is a table keyed on position. |
| 25 | Associate a member with a Traditional Council Office | **Missing** | Both ends exist, no join. See point 6. |
| 26 | Distinguish membership from employment at a Traditional Council Office | **Missing** | There is no employment record in the system, so the distinction is not made — it is vacuous. Needs a decision; see below. |
| 27 | Distinguish membership from traditional leadership appointments | **Done** | `Chief`, `Headsman` and `TraditionalCouncilMembers` are separate tables with separate lifecycles, and nothing conflates them. Satisfied structurally. |
| 28 | Allow a traditional leader to also serve as a member | **Partial** | Nothing forbids it, so it is possible. But `Chief` has no `CommunityMemberId` (Module 05 requirement 2, also Missing) and the member has no `ChiefId`, so the same person becomes two unrelated records and the system cannot tell. |

## User accounts, permissions and authority

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 29 | Create a system user account for a council member | **Missing** | `UserAccount` exists and works. No link from a member, no flow. |
| 30 | Assign system roles and permissions to a council member | **Partial** | `Role`, `UserRole`, `RolePermission` and `ControllerAction` exist and are enforced for users. Nothing connects a member to a user account, so this cannot be done *for a member*. |
| 31 | Must not automatically grant administrative permissions for membership | **Done** | Satisfied by absence: nothing grants anything on the strength of membership. Worth keeping deliberately when 29 is built. |
| 32 | Modify a member's responsibilities and permissions | **Partial** | Permissions, yes, through the role screens. Responsibilities do not exist (18, 24). |
| 33 | Assign approval authority to eligible members | **Missing** | No approval authority anywhere; the plot approval chain in Module 05 (requirements 39–44) is where this will land. |
| 34 | Prevent members acting outside their authorised responsibilities | **Partial** | `RolePermission` over `ControllerAction` is endpoint-level authorisation and does work. Responsibility-level and row-level scoping are missing — the same shared piece of work as 73–75. |

## Changes over a member's term

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 35 | Update personal and contact information | **Missing** | `UpdateTraditionalCouncilMemberAsync` throws. A registered member cannot be corrected at all — not a typo, not a phone number. |
| 36 | Change position without losing previous appointment history | **Missing** | No history table, and no update path to record a change on. |
| 37 | Renew or extend a term of office | **Missing** | `TermEnd` can only be set at registration, and only then. |
| 38 | Reappointment or re-election | **Missing** | Follows 36 and 37. |
| 39 | Record acting or temporary appointments | **Missing** | `eAppointmentStatus.Acting` exists and nothing on a member reads it. |
| 40 | Commencement and expiry of acting appointments | **Missing** | Follows 39. The same gap as Chief requirements 18 and 19. |
| 41 | Record vacancies against council positions | **Missing** | `CouncilLeadershipChange` from Chief Phase C is the proven shape — a position vacated and filled, append-only, with the seat held by the council and not the person. |
| 42 | Appoint a replacement to a vacant position | **Missing** | Follows 41. |
| 43 | Record a resignation | **Missing** | Only `IsActive`, which records that something happened and not what. |
| 44 | Record a retirement | **Missing** | As 43. |
| 45 | Record a death | **Missing** | As 43. |
| 46 | Record a suspension or removal, subject to procedure and authority | **Missing** | As 43, plus there is nowhere to record the authority or the procedure followed. |
| 47 | Reasons and supporting documentation for termination | **Missing** | The reason is a column on the change record; the documentation follows 15. |
| 48 | Reinstate a suspended member where authorised | **Missing** | Follows 46 and 49. |
| 49 | Statuses: Active, Suspended, Resigned, Retired, Term Expired, Removed, Deceased | **Missing** | The member has a `bool IsActive` and nothing else. `eAppointmentStatus` already carries Active, Suspended, Resigned, Retired, TermExpired, Removed and Deceased and is used by both `Chief` and `Councillor` — reuse it, do not add a second enum. |
| 50 | Notify authorised officials of upcoming term expirations | **Missing** | The notification pipeline is dead — recorded in `PROJECT-AUDIT.md`. |
| 51 | Identify members whose terms have expired | **Missing** | `TermEnd` is already stored. This is one query over a column that exists — the cheapest requirement in the module. |
| 52 | Restrict membership-dependent permissions when membership ends or is suspended | **Missing** | Follows 29, 30 and 49. |

## Meetings, tasks and declarations

These are other modules' work. Listed for completeness, not as a proposal.

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 53 | Appointment confirmation letters and certificates | **Missing** | Waits on the IronPDF replacement. |
| 54 | Membership identification cards | **Missing** | As 53. |
| 55 | Record attendance at meetings | **Missing** | **No meeting register exists.** Wanted now by four modules. `CulturalEvent` is the nearest thing and is not a council meeting. |
| 56 | Record apologies and absences | **Missing** | Follows 55. |
| 57 | View a member's meeting attendance history | **Missing** | Follows 55. |
| 58 | Assign tasks and responsibilities to members | **Missing** | No task entity. |
| 59 | Members view tasks assigned to them | **Missing** | Follows 58 and 29 — a member needs an account before they can log in and see anything. |
| 60 | Track the progress of assigned responsibilities | **Missing** | Follows 58. |
| 61 | Record declarations of interest and potential conflicts of interest | **Missing** | Nothing in the codebase. Self-contained and small; it needs 1 and 35 first. |

## Reading, searching and reporting

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 62 | Search by name, identification number or membership reference | **Missing** | There is no read method at all — `GetAllTraditionalCouncilMembersAsync` throws. Two of the three search keys do not exist as fields. |
| 63 | Filter by position, status, appointment type, village and term | **Missing** | Position and term exist; status, appointment type and village do not. |
| 64 | View all current and former council members | **Partial** | `TraditionalCouncilDetail.cshtml` lists a council's members. It cannot distinguish current from former (no status), shows the raw enum name, has no paging or filtering, and reads through the council rather than through this module. There is no members screen. |
| 65 | Complete appointment and position history of an individual | **Missing** | No history. Follows 36 and 41. |
| 66 | Statistics on composition, representation and demographics | **Partial** | A member count and the invented "stability" bar from point 9. Demographics would come from `CommunityMember` (gender, race, disability, year of dwellership) once requirement 2 is honest. |
| 67 | Identify potential non-compliance with composition requirements | **Missing** | Nothing records what the composition requirements are — a minimum size, a gender quota, a village-representation rule. Needs a decision before it can be built. |
| 68 | Generate and export a current membership register | **Missing** | Waits on the PDF decision. A client-side CSV export already exists on the offices page and is the cheap half. |
| 69 | Generate and export historical membership reports | **Missing** | Follows 65 and 68. |
| 70 | Consolidated member profile | **Missing** | No details screen exists, and six of the seven things the profile is meant to contain (appointments, positions, committees, responsibilities, documents, history) do not exist either. |

## Retention, access and audit

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 71 | Retain historical records after a member leaves office | **Partial** | Nothing is lost, but only because `Delete` throws. There is also no leaving *event* to retain the record through — a departed member is just `IsActive = 0`. |
| 72 | Prevent permanent deletion of historical records | **Partial** | The same accident. The repository's soft delete is still commented out — the real exposure the moment `DeleteTraditionalCouncilMemberAsync` is implemented. Five services sit behind that comment. |
| 73 | Prevent unauthorised access to confidential member information | **Partial** | Authentication and endpoint-level authorisation apply. There is no row-level scoping and no notion of which member fields are confidential. |
| 74 | Prevent unauthorised modification of appointments and positions | **Partial** | Nothing can be modified, because no update path exists. Satisfied by absence rather than by a control, and it stops being satisfied the day Phase A lands. |
| 75 | Prevent members accessing another Traditional Council's confidential information | **Partial** | `TraditionalCouncilMembers` is **not** in `TenantModelConfiguration`'s exemption list, so it carries a shadow `TenantId` and the global query filter applies — one tenant cannot see another's members, and the tenancy tests cover that. But a tenant may hold several councils, and within a tenant nothing scopes a member to one council's view. |
| 76 | Maintain a complete audit trail of membership activities | **Missing** | `CreatedBy` and `ModifiedBy` are hardcoded `"System"`, so the audit columns that exist record nothing, and there is no change table. |
| 77 | Record who performed each significant activity and when | **Missing** | As 76. `ICurrentUserContext.GetActor()` is the helper already used by `ChiefService` and `CouncillorService`. |

---

## Decisions I need from you

**1. Configurable positions (requirement 9).** Two options.

- *Complete the enum* — add `DeputySecretary`, add `[Display]` names, keep `Elder`, append
  only (ordinals are load-bearing). Cheap, honest about not being configurable, and
  requirement 9 stays **Partial** forever.
- *A `CouncilPosition` table* — name, whether a single person may hold it, its
  responsibilities (requirement 24), seeded with the six the specification names. Closes 9,
  20 and 24 together, and makes 19 (multiple positions) a join rather than a second row.

I lean to the table. It is more work in Phase A, but 20 and 24 come free with it, and
"single occupant" is a property of the position, which is exactly what the enum cannot
express.

**2. Membership versus office employment (requirement 26).** Is there an employment module
coming — staff at a council office, with posts, salaries and contracts — or is the Council
Office a place, and "employment" out of scope? If it is out of scope, I will mark 26
**Partial** with that stated, rather than leaving it open as though it were a gap.

**3. Composition requirements (requirement 67).** Non-compliance can only be detected
against a rule. Is there a statutory composition for a traditional council in your context
— a minimum or maximum size, a gender proportion, one member per village — that I should
model? Without one, 67 cannot be built at all.

## Proposed build order

| Phase | Covers | Reqs | Why here |
| --- | --- | --- | --- |
| **A. The record and a working service** | Validation, the signed-in actor, a duplicate check that looks at members, cancellation tokens, the read and update paths, contact details and address actually written, ID number / membership reference, appointing authority and appointment reference, term-date sanity, positions | 1, 2, 3, 4, 5, 6, 9, 12, 13, 14, 35, 76, 77 | **Start here, and there is no alternative.** Four of five methods throw; a member cannot be read or corrected; the only guard queries the wrong table. Nothing else in the module can be built on that. |
| **B. Status, history and the vacant seat** | `eAppointmentStatus` on the member, a `CouncilMembershipChange` table, resignation / retirement / death / suspension / removal / reinstatement with reasons, vacancies, replacements, expired terms, single-occupant and duplicate-membership rules | 20, 21, 36, 37, 38, 41–49, 51, 64, 65, 71, 72, 74 | The largest closable group — twenty requirements — and the pattern is proven three times over (`CouncillorChange`, `ChiefChange`, `CouncilLeadershipChange`). |
| **C. Appointment detail** | Appointment type, method, multiple positions, responsibilities per position, acting appointments with dates | 10, 11, 18, 19, 24, 39, 40 | Columns and one join table. Cheaper if decision 1 goes to the `CouncilPosition` table. |
| **D. Place and office** | Village / section / ward association, the Council Office link, the leader-is-also-a-member link | 7, 25, 28 | The relationships all exist at the other end; this is wiring. 28 also needs `Chief.CommunityMemberId`, which is Module 05 Phase D. |
| **E. Search, filters, register, statistics** | Search by name, ID and reference; filters; demographics; the consolidated profile | 62, 63, 66, 70 | Needs A, B and C to have something to search and show. Also where the invented "stability" bar goes. |
| **F. Committees** | Committees, subcommittees, committee positions | 22, 23 | Self-contained and genuinely new. Fine to defer. |
| **G. Accounts and permissions** | Member user accounts, roles, approval authority, revocation on leaving or suspension | 29, 30, 32, 33, 52 | After B, because what is revoked depends on status. 31 is already satisfied and must stay so. |
| **H. Row-level authorisation** | Scoping a member's reads and writes to their own council | 34, 73, 74, 75 | **Shared with Module 01's 91, Module 02's 43, Module 04's 47 and Module 05's 80, 92, 93.** Five modules now. It gets more expensive every module that passes. |
| **I. Other modules' work** | Meetings and attendance, tasks, declarations, documents, letters, cards, exports, notifications | 15, 16, 17, 50, 53–61, 67, 68, 69 | Build in their own modules. The meeting register is now wanted by four. |

### Recommendation

**Phase A**, and more firmly than in any module so far.

In Chief I argued for starting at Phase B because `ChiefService` had already had a pass and
Phase A was a short list of missing fields. The opposite holds here. This service has never
been touched: it cannot read a member, cannot correct one, hardcodes the actor, validates
nothing, over-posts an entity graph, and its single guard queries the wrong table. Phase A
is not polish — it is the difference between a module that stores data and one that merely
accepts it.

Phase A also closes the two audit requirements (76, 77) as a side effect of using
`ICurrentUserContext.GetActor()`, the way every slice since Village has.

If you want one larger slice, **A and B together** is coherent: B needs A's update path
anyway, and together they take the module from 5/17/55 to roughly 30 Done.
