# Module 03: TraditionalCouncilMembers — requirements traceability

Specification received 2026-12-06. First assessed against the code as at commit `c5b1792`
(Chief Phase C). **Updated after Phases A and B were built.**

**Status key** — `Done`: works, and I have exercised it or it was verified in an earlier
slice. `Partial`: something real is there but the requirement is not met as written; the gap
is stated. `Missing`: nothing in the codebase serves it.

77 requirements, numbered in the order given.

| | At assessment | After Phases A and B |
| --- | --- | --- |
| Done | 5 (6%) | **31 (40%)** |
| Partial | 17 (22%) | **15 (19%)** |
| Missing | 55 (71%) | **31 (40%)** |

Phases A and B were built as one slice. What they closed, and what they deliberately did
not:

- The service was rewritten. All five methods work, eight more were added, and every one
  takes a `CancellationToken`. The misdirected duplicate check is gone.
- A membership now carries its own particulars **only** for someone who is not on the
  residents' register; where a resident is named, that record is the source of truth and the
  service refuses a membership that tries to be both.
- `MembershipStatus` (`eAppointmentStatus`, reused — no second enum) and an append-only
  `MasterData.CouncilMembershipChange` table. Every appointment, status change, position
  change and term renewal lands in it with the actor, the reason, the effective date and,
  where the standing changed, the authority.
- Single occupancy of the five named offices is enforced twice: in the service, and by a
  filtered unique index that holds even against SQL written by hand. The same for a resident
  holding two current memberships.
- Deletion is refused outright, with a message telling the user to record how the membership
  ended instead.
- There are screens: a register with filters, composition tiles, a vacant-offices table and
  an expired-terms alert, and a member profile with the full history.
- **Not closed, and not pretended otherwise:** configurable positions (9), the procedure
  half of suspension and removal (46), supporting documentation (47), who is authorised to
  reinstate (48), and row-level scoping of who may modify which council's members (74). Each
  is stated in its row.

Verified over HTTP against a throwaway database: the register and profile render, a second
chairperson is refused with the message reaching the screen, a secretary is accepted, and a
resignation writes both the status and its history row. `tms_local` was not touched — the
migration will apply there, with its four guards, the first time you run the app.

---

## The assessment, as it stood at `c5b1792`

This section records what was found before the slice. It is left as written, because the
table's notes refer back to its numbered points; where a point has since been dealt with,
the requirement's own row says so.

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
| 1 | Register a new Traditional Council member | **Done** | Rewritten. `ModelState` is checked, the view model no longer carries an entity, names and identification go through `PersonValidation`, the actor is the signed-in user, and a refusal is a message on the screen rather than a 500. |
| 2 | Appoint an existing registered community member | **Done** | `ResolveIdentityAsync` loads the named resident and refuses an id that matches nobody. The over-posting vector is gone — no entity is assigned from the post. |
| 3 | Prevent unnecessary duplication of personal information | **Done** | Where a resident is named, their record is the source of truth for name, identification, contact and address, and the membership stores none of them. The membership's own particulars exist only for someone who is **not** on the register, and the service refuses a membership that supplies both. `Name` is a deliberate denormalised display cache, documented as such on the entity. |
| 4 | Personal and contact information | **Done** | `ApplyContactDetailsAsync` writes the `ContactDetails` child and the form collects it. A resident's contact details are read from their record instead. |
| 5 | Identification number or alternative identification reference | **Done** | `IDNumber` (SA identity number, Luhn-checked, with the foreign-passport escape `PersonValidation` already provides) plus `MembershipReference` — a `TCM-00001`-style reference generated per tenant and unique by index. A member who is not a registered resident has both. |
| 6 | Residential address | **Done** | `ApplyAddressAsync`, collected on the form. A resident's address comes from their record. |
| 7 | Associate with village, section or ward | **Done** | Phase D. `VillageId`, `VillageSectionId` and `WardId` on the membership, all three optional, each validated against the council: the village must belong to this council, the section to that village (checked against the section's own record, not the posted pair), and the ward must be one the council has declared through `TraditionalCouncilMunicipalWard` — not merely any ward in the municipality. A check constraint refuses a section with no village, so the pair cannot be half-recorded even by a crafted post. **This is deliberately not a copy of where the member lives**: a resident of one village may well be the council's member for another, and the profile shows both, labelled, with a note when they differ. Merging them would assert something nobody at the council said. This also gives requirement 67 something to count against. Exercised over HTTP: a section of the wrong village, a section with no village and an undeclared ward were each refused by their own message. |
| 8 | Assign a position to a council member | **Done** | `Position` is captured, written, validated against the enum, and now rendered by its display name everywhere it appears. |
| 9 | Configure available council positions | **Done** | Phase C. `CouncilPosition` is a per-tenant table with a maintenance screen (`CouncilMembers/Positions`): a council adds, renames, reorders and retires its own positions without a deployment. The seven the enum carried are seeded as system positions, each with a `LegacyOrdinal` tying it to the enum member stored memberships hold; their name and occupancy rule are protected, their order and availability are not. A position is retired rather than deleted, and only when nobody holds it. |
| 10 | Distinguish elected, appointed, designated and ex officio members | **Done** | Phase C. `eCouncilAppointmentType` (Elected, Appointed, Designated, Ex Officio) on the membership, collected at registration, correctable on the profile, shown on the profile, and refused when the posted ordinal is not one of the four. |
| 11 | Method through which the member was appointed or elected | **Done** | Phase C. `AppointmentMethod`, free text to 256 characters and distinct from the type — "elected at the community meeting of 12 March 2024" is the answer, and no dropdown holds it. |
| 12 | Appointment or election date | **Done** | `AppointmentDate`, and a date in the future is now refused. |
| 13 | Commencement and expiry dates of the term of office | **Done** | `TermStart` and `TermEnd`, with the end required to follow the start. |
| 14 | Authority responsible for appointing or recognising the member | **Done** | `AppointingAuthority` and `AppointmentReference`, collected on the form and shown on the profile. |
| 15 | Appointment references and supporting documentation | **Missing** | The reference is a column; the documentation is document upload, which this system does not have yet (`PlotDocument` is the only pattern). |
| 16 | Upload a photograph | **Missing** | `ImageUpload.SaveAsync` is the checked helper. |
| 17 | Upload appointment letters, identification documents and other documentation | **Missing** | Follows 15. |
| 18 | Assign multiple responsibilities | **Done** | Phase C. `CouncilResponsibility` rows against the member, with a date taken on and a date ended — ended rather than deleted, so the record survives. `GetMemberResponsibilitiesAsync` returns them together with the ones that come with the member's positions (requirement 24), each labelled by source, because that is the question anybody actually asks. |
| 19 | Assign multiple positions where permitted | **Done** | Phase C. `CouncilMemberPosition` — a row per position held, so a member holds their substantive seat plus any number of additional ones without a second membership row, which is what used to collide with 21. "Where permitted" is requirement 20's rule, checked across both places a position can be held. |
| 20 | Prevent conflicting appointments to single-occupant positions | **Done** | `FindPositionHolderAsync` refuses the appointment and names the holder; `IX_CouncilMembers_Council_Position_Occupied`, filtered on `IsActive = 1` and the five single-occupant ordinals, enforces it in the database as well. A suspended holder still blocks the seat — they have not lost it. Exercised over HTTP: a second chairperson was refused. **Phase C left this untouched on purpose** and added a second, matching filtered index over the holdings (`IX_CouncilMemberPosition_Council_Position_Occupied`). A filtered index cannot read another table, so the rule can only be expressed over a flag the indexed row carries; the substantive seat is therefore mirrored into a holding row, and the service checks both places. Verified over HTTP both ways: the chairpersonship was refused to a second member who already had the seat only as a mirror, and refused again where only the membership column knew of it. |
| 21 | Prevent duplicate active membership records for the same individual | **Done** | `FindActiveMembershipAsync` matches on `CommunityMemberId` where there is one and on `IDNumber` where there is not, backed by two filtered unique indexes. This is what the misdirected check in point 2 was meant to be. |

## Committees, offices and what a member is not

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 22 | Assign members to committees and subcommittees | **Done** | Phase F. `CouncilCommittee` belongs to a council and carries an optional parent, so a subcommittee is a committee with a parent rather than a second kind of thing — one level only, enforced in both directions. `CouncilCommitteeMember` seats a *membership*, not a person, so somebody appointed twice over the years does not inherit their predecessor's committee service. The screen is `Views/CouncilMembers/Committees.cshtml`; disbanding is recorded with a date and reason and closes every seat still open on the committee, and ending a membership closes its seats in the same save that ends the membership. |
| 23 | Designate committee chairpersons and other committee positions | **Done** | Phase F. `eCommitteePosition` — committee member, chairperson, deputy chairperson, secretary — with the last three single-occupant, held by a filtered unique index on (tenant, committee, position). Deliberately an enum and not a configurable table, the opposite of Phase C's choice for council positions: requirement 9 asks in so many words for configurable *council* positions and nothing asks for configurable committee ones, so a second catalogue and its maintenance screen would be work nobody asked for. Occupancy is within a committee, not within a council, so one council may have a chairperson on each of its committees. |
| 24 | Responsibilities associated with each council position | **Done** | Phase C. The same `CouncilResponsibility` table, keyed on the position instead of the person — whoever holds the position inherits them, and a member's screen says so rather than letting them be ended for one holder. A check constraint allows exactly one owner per row, so a responsibility cannot belong to both or neither. |
| 25 | Associate a member with a Traditional Council Office | **Done** | Phase D. `TraditionalCouncilOfficeId` on the membership, optional, refused when the office belongs to another council. Collected at registration and correctable on the profile, because which office a member works from is a fact a council revises. |
| 26 | Distinguish membership from employment at a Traditional Council Office | **Missing** | There is no employment record in the system, so the distinction is not made — it is vacuous. **Phase D did not change this.** Requirement 25 now associates a member with an office, which is the membership side; the employment side would need an employment record of its own (a post, an appointment, a salary, a contract), and inventing one would be guessing at a module nobody has specified. Still needs a decision; see below. |
| 27 | Distinguish membership from traditional leadership appointments | **Done** | `Chief`, `Headsman` and `TraditionalCouncilMembers` are separate tables with separate lifecycles, and nothing conflates them. Satisfied structurally. |
| 28 | Allow a traditional leader to also serve as a member | **Done** | Phase D. `ChiefId` and `HeadsmanId` on the membership. The membership is now held by exactly one of three things — a registered resident, the council's senior traditional leader, or one of his headmen — enforced by `CK_CouncilMembers_OneIdentitySource` as well as by the service, which names all three in its refusal. A leader's name, identification number and contact details are read from their leadership record and **never copied onto the membership**, which is requirement 3's reasoning applied to a leader: previously the only way to record this was to type the chief's particulars in by hand, creating a second version of a person the system already held. The leader must be the council's own: the chief must be the one the council's record points at, and a headman must serve under that chief and still be in office. `IX_CouncilMembers_Council_Chief_Active` and `IX_CouncilMembers_Council_Headsman_Active`, both filtered unique, give a leader the same one-current-membership guarantee a resident and an identification number already had. Who holds a membership is **not** a correction — a different person serving is a new appointment — and the edit path pins the leader link together with the resident link and the position; a crafted post adding a leader to a standing membership was ignored over HTTP. The profile says which kind of leader, because that is why the membership carries no particulars of its own. |

## User accounts, permissions and authority

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 29 | Create a system user account for a council member | **Done** | Phase G. `CouncilMembers.UserAccountId` joins a membership to a login, with a real foreign key and `IX_CouncilMembers_UserAccount_Active` - filtered unique - so one account serves at most one *current* membership and a person re-appointed later keeps the account they had. The member profile carries a System access panel that creates an account or links one that already exists; account creation goes through `UserAccountService.RegisterAsync`, so the cross-tenant username uniqueness, the email format, the password rules and the licensed-seat check are the ones that already existed rather than a second set written here. The account is created **confined to the membership's own council** - registration had been dropping `TraditionalCouncilId` on the floor, so every account was created able to read every council whatever the form said, which is fixed here. An account confined elsewhere, or not confined at all, is **refused** rather than quietly confined: confining an account decides what a person can see, and doing it as a side effect of linking somebody to a seat would silently cut an administrator off from every other council. Nothing is created for a membership that has ended or is suspended. |
| 30 | Assign system roles and permissions to a council member | **Done** | Phase G. The System access panel on the member's profile grants roles to the account the membership signs in with, and `UserRole.TraditionalCouncilMemberId` records that the grant was made on the strength of that seat. That provenance is the whole point: the account's own screen and the member's screen own different grants, so setting a member's roles cannot strip an administrator's, and the account screen cannot silently undo what a seat was given — it says so in words rather than appearing to obey and not obeying. A role the account already holds in its own right is reported rather than granted a second time, because the filtered unique index allows one live grant of a role per account and a duplicate would make a membership ending look as though it had taken away access that was never the seat's. |
| 31 | Must not automatically grant administrative permissions for membership | **Done** | Still Done, and now deliberately rather than by absence. Phase G built 29 and 30 without giving the membership any power to confer a role: creating an account for a member grants nothing, linking one grants nothing, and no position, standing or committee seat implies a permission anywhere in the code. Three tests assert exactly that — a created account, a linked account, and a member's grant list after each — so it is a property that will break loudly rather than erode. |
| 32 | Modify a member's responsibilities and permissions | **Done** | Both halves now. Responsibilities were closed by Phase C (18 and 24) and are editable from the member's profile; permissions are closed by Phase G, and *for a member* rather than only for an account — the panel sets the seat's roles to exactly what is ticked, which is a change rather than an accumulation: a role removed is revoked and the revoked row stays as the record that it was once held. |
| 33 | Assign approval authority to eligible members | **Missing** | No approval authority anywhere; the plot approval chain in Module 05 (requirements 39–44) is where this will land. |
| 34 | Prevent members acting outside their authorised responsibilities | **Partial** | `RolePermission` over `ControllerAction` is endpoint-level authorisation and does work. Row-level scoping is no longer missing for this module or for the places: Phase H confines a user to their own council on read and refuses a write outside it. What is still missing is the *responsibility* half - a member's recorded responsibilities (`CouncilMemberResponsibility`) have no bearing on what they may do, and reinstatement and approval are still gated only by the controller-and-action check that covers the whole screen. Naming those acts as permissions of their own is small, separate work (see 48). |

## Changes over a member's term

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 35 | Update personal and contact information | **Done** | `UpdateTraditionalCouncilMemberAsync` is implemented, with the contact and address children created rather than hung unsaved off the navigation — a bug the tests caught, recorded in `PROJECT-AUDIT.md`. A linked resident's own details are still corrected on their record, not here. |
| 36 | Change position without losing previous appointment history | **Done** | `ChangePositionAsync` writes the new position and appends a `Position` change carrying the old value, the new one, the reason and the effective date. Occupancy of the destination seat is re-checked. |
| 37 | Renew or extend a term of office | **Done** | `RenewTermAsync`, appending a `Term` change. |
| 38 | Reappointment or re-election | **Done** | Renewing the term of a member whose term had expired restores them to Active and writes a **second** history entry for the standing, so the reappointment reads as one in the history rather than as a silent date edit. Occupancy is re-checked, because the seat may have been filled while the term was lapsed. |
| 39 | Record acting or temporary appointments | **Done** | Phase C. `CouncilMemberPosition.IsActing`, a holding of its own rather than a status — which is why a member can act in one position while substantively holding another, the usual arrangement when the substantive holder is suspended. An acting appointment **must** carry an end date: acting without one is simply holding the position, and the limit is the whole value of the distinction. Acting rows are excluded from the occupancy index for the same reason. |
| 40 | Commencement and expiry of acting appointments | **Done** | Phase C. `HeldFrom` and `HeldUntil`, with the end refused before the start. `GetLapsedActingAsync` lists acting appointments that have run past their end date, and the member's screen says so at the top — an acting appointment nobody closed is somebody exercising a position they are no longer entitled to. A departure brings a later end date **forward** rather than leaving it standing; that was a real bug, found over HTTP after the unit tests passed, and it now has a test of its own. |
| 41 | Record vacancies against council positions | **Met** | `GetVacantPositionsAsync` derives the vacancies in the five single-occupant offices, and now also the empty **ordinary** seats, which requirement 67 unblocked by recording the determined size on `CouncilCompositionRule.MaximumMembers`. Both halves are derived and never stored: a stored seat count is a second thing to keep in step with the memberships. The named offices are subtracted from the shortfall so a vacant chairpersonship is not counted twice — twelve determined seats with one chairperson serving and four offices vacant is seven empty ordinary seats, not eleven. Where no size has been determined the register says so in words rather than showing nothing, because "no empty ordinary seats" and "nobody has recorded how many seats there are" are different facts and only one of them is reassuring. Verified over HTTP as well as by test, and the empty-seats arithmetic caught all eight mutations put to it. |
| 42 | Appoint a replacement to a vacant position | **Done** | The vacant-offices table appoints straight into the named seat. |
| 43 | Record a resignation | **Done** | `SetMembershipStatusAsync` with `Resigned`: the standing changes, `IsActive` follows it, and a `Status` history row records the previous value, the reason, the effective date and the authority. Exercised over HTTP. |
| 44 | Record a retirement | **Done** | As 43, `Retired`. |
| 45 | Record a death | **Done** | As 43, `Deceased`. |
| 46 | Record a suspension or removal, subject to procedure and authority | **Partial** | Both are recorded, with the reason and an `Authority` field added to the change record for exactly this requirement. A suspension deliberately does **not** end the membership or free the seat. What is missing is *procedure*: there is no approval step, so the system records that an authority was claimed and cannot establish that one was obtained. |
| 47 | Reasons and supporting documentation for termination | **Partial** | The reason is required and stored. Supporting documentation follows 15 — this system has no document upload yet. |
| 48 | Reinstate a suspended member where authorised | **Partial** | Reinstatement works, and suspension is the **only** route back to Active: a member who resigned, retired, was removed or died is a new appointment, and an expired term is renewed rather than re-flagged — each refused with a message saying which. "Where authorised" is still the gap. Phase G built the grant side of it — a member's account, the roles it carries, and permissions that go when the seat goes — but reinstatement itself is gated only by the table-driven controller-and-action check that already covered the whole screen, so "who may reinstate" is a matter of how the role table happens to be configured rather than something the code insists on. Naming the act as a permission of its own is what is left. |
| 49 | Statuses: Active, Suspended, Resigned, Retired, Term Expired, Removed, Deceased | **Done** | `MembershipStatus` on the member, using the existing `eAppointmentStatus` — no second enum. The service accepts exactly the seven the specification names and refuses the rest. `Dismissed` serves "Removed"; its display name was left alone because the Chief and Councillor screens share the enum. |
| 50 | Notify authorised officials of upcoming term expirations | **Missing** | The notification pipeline is dead — recorded in `PROJECT-AUDIT.md`. |
| 51 | Identify members whose terms have expired | **Done** | `GetExpiredTermsAsync` finds serving members whose `TermEnd` has passed — whether or not anyone has marked them expired — and the register shows them in an alert. Renewing or recording the expiry clears it. |
| 52 | Restrict membership-dependent permissions when membership ends or is suspended | **Done** | Phase G. `SetMembershipStatusAsync` withdraws every grant tagged with the membership, in its own `SaveChangesAsync` beside the release of positions and committee seats — a cross-service call would save separately, and a failure between the two saves would leave a removed member still able to act for the council. Both cases the requirement names are handled and they are not the same: an ending is final, a suspension is current and reversible, so a suspension withdraws the seat's permissions while leaving the seat itself intact. Reinstatement (48) gives back **what the suspension took and nothing else** — `UserRole.WithdrawnWithMembership`, held to a revoked, membership-earned grant by `CK_UserRole_WithdrawnWithMembership`, is how a withdrawal is told from a decision, so a role an administrator deliberately removed stays removed. A role the account has acquired in the meantime is skipped rather than restored on top of itself. The permission cache is invalidated after the save, because a withdrawal that waits out a sixty-second cache is not a withdrawal. Whatever the account holds in its own right survives throughout: losing a seat is not a reason to take away a person's other access. |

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
| 62 | Search by name, identification number or membership reference | **Done** | Closed early, as a by-product of building the register: `GetMembersAsync` searches the name, the membership reference, the membership's own identification number **and** the linked resident's. All three keys now exist as fields. Phase E added a fourth: a membership held by a chief or a headman carries no identification number of its own, so the search reaches through to the leader's record — without it, searching for a senior traditional leader by their identification number found nothing. |
| 63 | Filter by position, status, appointment type, village and term | **Done** | All five are filters on the register now that appointment type (10) and village (7) exist as fields. Term is the one filter with no stored column behind it: `eCouncilTermFilter` asks five questions of the dates — running, expired, open-ended, not recorded, or any — because a term is two nullable dates and "expired" is a comparison against today, not a value. The village list comes from the membership service's own place choices, so a village offered as a filter is a village the register can hold. |
| 64 | View all current and former council members | **Done** | `Views/CouncilMembers/Index.cshtml` — the module's own register, reading through this service rather than through the council. Serving and former are distinguished by `MembershipStatus`, former members are included on request and badged, and positions render by display name. |
| 65 | Complete appointment and position history of an individual | **Done** | The profile shows every change against the member — appointment, position, standing and term — oldest first, with the actor, the reason, the authority and the effective date. Also served as JSON by the `History` action. |
| 66 | Statistics on composition, representation and demographics | **Done** | `GetCompositionAsync` now answers all three halves. Composition: serving, former, suspended, vacant offices, expired terms, a breakdown by position and one by appointment route that lists every route including the ones at zero, plus the number of seats held by traditional leaders. Representation: a count per village of the council, ordered so a village with nobody answering for it comes first, with the members who have no village recorded reported separately as a gap in the record rather than folded into a village. Demographics: gender, disability, population group, age band and median length of residence, read from `CommunityMember` for members on the residents' register and from the `Chief` row for a senior traditional leader. Every figure states its own denominator and `NotRecorded` is reported rather than absorbed, because the three sources know different amounts about different people. The service deliberately does not mine the identification number for sex or birth date: that would turn a validation rule into a source of demographic fact, and the century digit makes the birth date a guess. The invented "stability" bar from point 9 remains deleted. |
| 67 | Identify potential non-compliance with composition requirements | **Done** | `CouncilCompositionRule` records what **this** council is required to look like — a smallest and largest size, a threshold for women, a threshold for elected members, and three rules it may hold itself to (every village represented, the senior traditional leader seated, the office bearers' positions filled) — with the authority for the determination recorded alongside it, because a threshold nobody can account for is worse than no threshold. `CouncilComplianceService` judges Phase E's figures against it and reports six checks; it takes the composition as an argument rather than counting the council again, so the figures on the screen and the figures the findings come from are the same figures. **Per council rather than constants in code**, for the reasons under decision 3 below. Three things the design turns on: a council with nothing recorded produces no findings and is **not** reported compliant, because a clean panel for a council nobody has set requirements for would be the most misleading thing this feature could show; a threshold left blank means not recorded, not zero, and its check is skipped with the reason said out loud; and the requirement's word is "potential", so a shortfall is called **Not met** only when it holds after every unrecorded member is counted in the council's favour, and **Cannot be confirmed** otherwise — the two call for different actions, capture the data or appoint somebody. Covered by 38 tests against 25 deliberate mutations, all caught; the migration was applied to a database sitting at the previous migration with its verification SQL passing and its re-run guard confirmed firing; and all three panel states were driven over HTTP — nothing recorded, the six findings in order with their denominators, and the compliant panel still reporting what it did not check. The HTTP pass found one real flaw the tests could not: the women finding printed "even if every member whose gender is unrecorded were a woman" when nobody's gender was unrecorded, which is a vacuous clause in exactly the case a well-kept council is in. |
| 68 | Generate and export a current membership register | **Missing** | Waits on the PDF decision. A client-side CSV export already exists on the offices page and is the cheap half. |
| 69 | Generate and export historical membership reports | **Missing** | Follows 65 and 68. |
| 70 | Consolidated member profile | **Partial** | `Views/CouncilMembers/Details.cshtml` carries the person, the appointment, the standing, the term, the area and office they answer for, the village they live in, the positions they hold and their current duties, with the full history and every action reachable from it. A member on the residents' register now shows the contact details and address from their community member record, labelled with where they came from — `MemberIncludes` had never loaded those two navigations, so the panel had been rendering blank for exactly the members who had the data. Responsibilities (18, 24) are in, from both of their sources: a duty carried by the position and a duty pinned to the member. Committees are in as of Phase F: the profile now names each committee the member sits on, the position they hold within it, the parent where it is a subcommittee, and seats that have ended with their reason — a seat on a committee since disbanded is shown with the committee marked as gone rather than dropped, because it is still service the member gave. Still out: documents (15–17), which do not exist anywhere yet, and that is the only thing holding this at Partial. |

## Retention, access and audit

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 71 | Retain historical records after a member leaves office | **Done** | By design now rather than by accident. A departure is an event — the standing, the reason, the authority and the date — and the membership and its history both remain. The `Down` migration refuses to run if any history exists rather than discarding it. |
| 72 | Prevent permanent deletion of historical records | **Done** | `DeleteTraditionalCouncilMemberAsync` refuses and says why: *"Council membership records are retained and cannot be deleted. Record how the membership ended instead."* There is no delete action on the controller and the history table is append-only. The commented-out soft delete in the repository is still the standing exposure for the other five services — recorded in `PROJECT-AUDIT.md`, not reintroduced here. |
| 73 | Prevent unauthorised access to confidential member information | **Partial** | Authentication and endpoint-level authorisation apply, and Phase H added row-level scoping by council - first for this module (see 75), then for the places and the people in them: villages, village sections, the residents' register and the municipal ward declarations. That last one closed a leak nobody had looked for: `CommunityMembersService` mentioned no council anywhere, so a clerk confined to one council was still shown every resident the installation held, with their identification numbers. What is still missing is any notion of which member *fields* are confidential: within a council every signed-in user sees every field. |
| 74 | Prevent unauthorised modification of appointments and positions | **Partial** | As predicted, this stopped being satisfied by absence the moment Phase A landed, and is now Partial for a real reason. Every write is authenticated, antiforgery-protected, attributed to the signed-in user and appended to the history, so an unauthorised modification cannot be made anonymously or silently. Phase H added the control that was missing: a confined user cannot modify another council's membership, because the save refuses a write outside the council they are signed in to, reading both the new value and the original one. What is still missing is finer than a council - *which* official within a council may change an appointment is still a matter of how the role table happens to be configured (see 34 and 48). |
| 75 | Prevent members accessing another Traditional Council's confidential information | **Met (Module 03 and the places)** | Phase H. Until now `TraditionalCouncilMembers` carried a shadow `TenantId` and the tenant query filter applied, so one tenant could not see another's members — but a tenant holds several councils, and within a tenant nothing scoped a member to one council, so every screen took `councilId` from the query string and trusted it. A clerk of one council could read another's register by editing a URL. `UserAccount` now records the council an account is confined to; sign-in mints a `councilId` claim; and a council conjunct is ANDed onto the global query filter of this module's council-bearing entities, so a confined user cannot load another council's row by any route — including `Details`, which names no council at all. Writes are refused at save time rather than filtered, because EF Core does not filter inserts and an update can move a row between councils. Null means "not confined", which is what an administrator is, so nothing changes for them. The pickers are part of this too: the resident picker was offering every resident in the tenant by name, and the save path accepted any of them, so a confined clerk could read and appoint people living under another council. The picker now offers a confined user their own council's residents alone, the save path no longer needs a guard of its own - the council filter applies to `CommunityMember`, so another council's resident simply is not there, and that is the better answer because naming the person and their council is the disclosure being prevented. For an unconfined administrator the outsiders are labelled with the council they live under rather than shown silently. **Met for Module 03, the places and their residents** — the second pass added `Village`, `VillageSection`, `CommunityMember` and `TraditionalCouncilMunicipalWard`, each with the reason beside it, and the last of those made Module 04's stated rule true for the first time - `CouncillorService` said in a comment that a council which has declared no municipal wards sees no councillors, while the query it derived the list from filtered on `IsActive` and nothing else, so every council saw every councillor. Still outside it: plots (Module 01, requirement 92), chiefs and headmen (Module 02, requirement 94), and the council positions, which are per tenant by design. |
| 76 | Maintain a complete audit trail of membership activities | **Done** | `CouncilMembershipChange` is append-only and records every appointment, position change, standing change and term change. The change and its history row are saved together or not at all — `AppendChangeAsync` deliberately does not save on its own. The migration backfilled an `Appointment` row for every existing membership. |
| 77 | Record who performed each significant activity and when | **Done** | `GetActor()` over `ICurrentUserContext`, the same helper `ChiefService` and `CouncillorService` use, on both the audit columns and every history row. Verified over HTTP: a status change recorded through the form was attributed to the signed-in user, not to `"System"`. Rows written by the migration say so plainly, and the ones whose cause was never captured say that too rather than inventing a reason. |

---

## Decisions

**1. Configurable positions (requirement 9) — answered, reversed, and now closed in Phase C.**

I had leaned to a `CouncilPosition` table. In Phase B I built the enum instead, because a
table closes requirement 9 only if someone can actually use it to add a position — which
means an admin screen. Without one, a table is just an enum with a slower lookup and a
seeding migration, and 9 would have been marked Done while nobody could configure anything.

Phase C built the table **and** its screen, so 9 and 24 closed together as planned. What I
did not foresee is how much the enum had to stay:

- Single occupancy (requirement 20) is guaranteed by a **filtered unique index**, and a
  filtered index cannot read another table. The rule can only be expressed over values the
  indexed row carries itself. Moving occupancy wholly onto the configurable row would have
  traded a database-level guarantee — one Phase B proved — for a service-level check.
- So the membership's `Position` column stays authoritative for the **substantive** seat,
  with its index untouched, and every substantive seat is **mirrored** into
  `CouncilMemberPosition`. The mirror is what lets an additional or acting holding be checked
  against a substantive one in one place. `LegacyOrdinal` ties each seeded position back to
  the enum member stored memberships hold.
- The cost is two things that must agree. The service writes the column and the mirror
  together, the migration verifies they agree before it finishes, and a position added after
  deployment has no ordinal — so it can be held as an additional position but not as a
  substantive seat. That is a real limitation, stated here rather than buried.

`CouncilPositionRules.SeededPositions` is now the single list the migration, the startup
seeder and the tests all work from, so the seeded rows and the enum cannot drift.

**2. Membership versus office employment (requirement 26).** Still open. Is there an employment module
coming — staff at a council office, with posts, salaries and contracts — or is the Council
Office a place, and "employment" out of scope? If it is out of scope, I will mark 26
**Partial** with that stated, rather than leaving it open as though it were a gap.

**3. Composition requirements (requirement 67) — answered, and the answer was "neither
constants nor nothing".**

The question was whether there is a statutory composition for a traditional council to
model. There is one in the statute, and modelling it as constants would still have been
wrong, for three reasons that only came out while looking it up.

- **The statute does not state one set of numbers that holds everywhere.** The requirement
  that at least a third of a council's members be women comes with an express proviso that a
  lower threshold may be determined for a particular council where too few women are
  available. So the threshold is a fact about *this* council, set by somebody with the
  authority to set it.
- **The council's size is not in the statute at all.** The number of members a council is to
  have comes from a formula published by the Minister against the size of the community, so
  it differs council by council and cannot be derived in code.
- **The Act is contested.** In *Mogale and Others v Speaker of the National Assembly*
  (30 May 2023) the Constitutional Court declared the Traditional and Khoi-San Leadership Act
  3 of 2019 invalid for want of public participation and suspended the declaration for
  twenty-four months. That period ran out in May 2025, and the replacement Bill was published
  for comment in November 2024. Numbers written into a service would be this system asserting
  a legal position on which Parliament has not settled — in every tenant, silently, with no
  record of who decided it.

So `CouncilCompositionRule` is a per-council row, every threshold nullable, with the
authority for the determination recorded beside it. Nothing is seeded and nothing is
backfilled: a council starts with no requirements, which the screen reports as "no
composition requirements recorded" rather than as compliance. The maintenance form offers the
statutory figures as placeholders rather than pre-filled values, so somebody has to type them
— a pre-filled form invites a save that records a determination nobody made, and that is
afterwards indistinguishable from one they did.

**This also removed the obstacle in requirement 41**, which needed an establishment size to
count empty ordinary seats against; `MaximumMembers` is now that size. The listing itself is
not built — see 41.

## Build order

| Phase | Covers | Reqs | Why here |
| --- | --- | --- | --- |
| **A. The record and a working service** ✅ **built** | Validation, the signed-in actor, a duplicate check that looks at members, cancellation tokens, the read and update paths, contact details and address actually written, ID number / membership reference, appointing authority and appointment reference, term-date sanity, positions | 1, 2, 3, 4, 5, 6, 9, 12, 13, 14, 35, 76, 77 | **Start here, and there is no alternative.** Four of five methods throw; a member cannot be read or corrected; the only guard queries the wrong table. Nothing else in the module can be built on that. All closed except 9, which stays Partial by the decision above. |
| **B. Status, history and the vacant seat** ✅ **built** | `eAppointmentStatus` on the member, a `CouncilMembershipChange` table, resignation / retirement / death / suspension / removal / reinstatement with reasons, vacancies, replacements, expired terms, single-occupant and duplicate-membership rules | 20, 21, 36, 37, 38, 41–49, 51, 64, 65, 71, 72, 74 | The largest closable group — twenty requirements — and the pattern is proven three times over (`CouncillorChange`, `ChiefChange`, `CouncilLeadershipChange`). Closed except 41 (half of it, see 41), 46 (procedure), 47 (documents), 48 and 74 (authorisation). 62 came free with the register. |
| **C. Appointment detail** ✅ **built** | Appointment type, method, configurable positions with a maintenance screen, multiple and acting positions with dates, responsibilities of a position and of a person | 9, 10, 11, 18, 19, 24, 39, 40 | All eight closed. It was not "columns and one join table": three tables, two screens, and the mirror that requirement 20's filtered index forced. See decision 1. |
| **D. Place and office** ✅ **built** | Village / section / ward association, the Council Office link, the leader-is-also-a-member link | 7, 25, 28 | All three closed. It was not quite "wiring": the association had to be kept distinct from the member's residence, and 28 needed the membership's identity to become one-of-three rather than one-or-none. **It did not need `Chief.CommunityMemberId`** after all — the membership points at the `Chief` row directly, so the leader's particulars are read from the record that owns them without Module 05 having to link a chief to a resident first. 26 stays Missing: there is still no employment record to distinguish membership from. |
| **E. Search, filters, register, statistics** ✅ **built** | Search by name, ID and reference; filters; demographics; the consolidated profile | 62, 63, 66, 70 | 62, 63 and 66 closed; 70 stays Partial on committees and documents alone. It read as the cheap phase and was not: term is a filter with no column behind it, the demographics have three sources that know different amounts, and the profile had been rendering blank contact details and addresses for precisely the members whose records held them. Nothing new was stored — the whole phase is reads over what A to D already wrote. |
| **F. Committees** | Committees, subcommittees, committee positions | 22, 23 | Self-contained and genuinely new. Fine to defer. |
| **G. Accounts and permissions** | Member user accounts, roles, approval authority, revocation on leaving or suspension | 29, 30, 32, 33, 52 | After B, because what is revoked depends on status. 31 is already satisfied and must stay so. |
| **H. Row-level authorisation** | Scoping a member's reads and writes to their own council | 34, 73, 74, 75 | **Shared with Module 01's 91, Module 02's 43, Module 04's 47 and Module 05's 80, 92, 93.** Five modules now. It gets more expensive every module that passes. |
| **I. Other modules' work** | Meetings and attendance, tasks, declarations, documents, letters, cards, exports, notifications | 15, 16, 17, 50, 53–61, 68, 69 | Build in their own modules. The meeting register is now wanted by four. **67 has left this list**: it was parked here as a reporting concern, and it turned out to belong in this module, because what it needs is a record of the council's own requirements and the counts Phase E already produced. |

### Where this leaves the module

A and B were built together, as you asked, then C, then D, then E, then requirement 67 on its
own. Of 77 requirements: **52 Done, 8 Partial, 17 Missing** (A and B left it at 31 / 15 / 31;
C closed 9, 10, 11, 18, 19, 24, 39 and 40; D closed 7, 25 and 28; E closed 63 and 66 and left
70 Partial on committees and documents alone; 67 closed itself and removed the obstacle in
41; F closed 22 and 23, and left 70 Partial on documents alone; G closed 29, 30, 32 and 52, and
kept 31 true deliberately rather than by absence). Nothing was marked Done that I have not either exercised over HTTP or covered with a test
that I then broke on purpose to prove it bites.

Phase E's own count: no new columns and no migration — it is all reads — plus one enum, five
view-model records, 16 tests and sixteen deliberate mutations, every one of them caught, run
strictly one at a time after Phase D taught me that two mutations in a batch cover for each
other. The suite went 372 → 388.

Three things it found, two of them mine:

- **A semantic error of my own.** `CommunityMember.YearOfDwellership` is a calendar year, fed
  from the community member form's year of occupancy. My first median reported the median
  *year* under a "years in the area" label — 2008 read as a length of time. It is now
  `today.Year - YearOfDwellership`, with a year in the future treated as a capture error and
  left out rather than counted as a negative stay.
- **An arbitrary median.** `years[years.Count / 2]` returns the upper of two middles; a test
  expecting 10 got 20. It now averages the two middles, rounding away from zero.
- **A real display gap, pre-existing.** `MemberIncludes` had never loaded
  `CommunityMember.ContactDetails` or `CommunityMember.Address`, so a member on the residents'
  register — the only kind with those records — showed a blank contact number, email and
  address. Fixed under requirement 70, and the profile now says where the values came from.

One decision worth recording:

- **The demographics do not read the identification number.** A South African identification
  number encodes sex and a birth date, and mining it would have filled in every gap at once.
  It is refused on two grounds: it turns a validation rule into a source of demographic fact
  nobody at the council asserted, and the century digit makes the birth date a guess. Instead
  every figure carries its own denominator — "of 2 on the residents' register", "of 3 known" —
  because the three sources a membership can have (a resident's record, a chief's record, or
  nothing at all) know different amounts about different people, and `NotRecorded` is reported
  rather than absorbed into a total.

Phase D's own count: six columns, two check constraints, two filtered unique indexes, 31
tests, thirteen deliberate mutations. Eleven were caught at once. Of the other two, one was
a batching mistake of mine rather than a survivor — disabling the chief duplicate check
looked uncaught only because a second mutation in the same batch let the chief's ID number
be copied onto the membership, so the ID-number check caught the duplicate instead; isolated,
it fails as it should, and the failure message confirms the filtered index is the backstop
while the service check is what produces a readable refusal. The one real survivor was a
weak test, not weak code: removing the leader link from the fields the edit path pins left
the stored columns untouched (they are never written on a correction) but resolved the
member's **displayed name** from the leader named in the post, so the membership would have
read "Mr Lerato Lerato" while the chief still held the seat. The test now asserts the name
and has been proven to fail without the pinning.

Two decisions worth recording, both visible in the code:

- **The association is not the residence.** A member's village, section and ward are the area
  they answer for *on the council*. `CommunityMember` already carries a required village and
  ward — where they live. These are different facts, and the profile shows both rather than
  one: a resident of Ga-Mphahlele may be the council's member for Ga-Molepo, and no backfill
  copied residences into the new columns, because that would have put a claim in every row
  that nobody made and that would afterwards be indistinguishable from a deliberate one.
- **The pickers come from the membership service, not from the village, ward, office and
  leadership services.** `GetPlaceChoicesAsync` answers the same question `ValidatePlacesAsync`
  refuses on, from the same queries, so a choice that is offered is a choice the save accepts.
  Where the two were tempted to differ — an inactive chief — the choice was made explicitly
  and commented: the council's own `ChiefId` is the authority on who its leader is, so neither
  side filters on it, while a headman who has left office is left out of the picker *and*
  refused by the service.

Phase C's own count: three tables, two screens, 37 tests, twelve deliberate mutations. Ten
mutations were caught at once; the two survivors each exposed something real — an untested
fallback path, and a test that passed for the wrong reason because a check constraint was
doing the service's job — and both are now covered. Three genuine bugs were found, two of
them only by verification rather than by the tests: a check constraint written as
`(a IS NULL) <> (b IS NULL)`, which is not valid T-SQL and broke every test at
`CREATE TABLE`; a startup seeder that read the tenants back before they were saved, so a
brand-new database seeded no positions at all; and a departure that left a resigned member
acting as chairperson for another four months, because the release looked only for holdings
with no end date and an acting appointment always has one.

Phase F's own count: two new tables and one migration, one enum appended, five refusals that
no index can express, and one bug found by reading my own screen rather than by a test — the
committee list rendered each committee's seats from a collection the list query never filled,
so every committee would have read "nobody has been seated on this committee" however many
members sat on it. The tests did not catch it because they asked the single-committee read,
which does load the seats.

Phase G's own count: three columns, two migrations, one check constraint, two foreign keys and
two indexes — and four pre-existing faults in the permission table that had to be fixed before
any of it could stand up. `UserRole.UserId` held a `UserAccount` identifier with no foreign key
and no index, while two invented shadow columns carried the only indexes on the user side, one
of them a live foreign key from the permissions table into the survey tables that no row had
ever used. Re-granting a revoked role inserted a second row rather than reviving the first, with
nothing to stop it. And the permission cache invalidation was commented out, which — not
anything in the authentication cookie — is why granting a role appeared to need a restart. 41
tests and eighteen deliberate mutations. One survivor was a genuine equivalence (`.IsRequired()`
on a non-nullable `Guid`, which EF infers anyway) and one was a real test gap: the tests revived
*a* revoked grant without caring which, so a test now names the row that must come back.

The cheapest things left, in order:

1. **Phase H, row-level authorisation**, is now shared across five modules and is the single
   largest piece of unclaimed work in the system. It gets more expensive every module that
   passes. Three Partials in this module alone (73, 74, 75) wait on it, plus 34 and 48.
2. **Documents (15–17)** are now the only thing holding requirement 70 at Partial, and the
   only committee-adjacent gap left: a committee's minutes and resolutions have nowhere to
   live, which is Phase I's business.
3. **Naming the acts that need authority of their own (34, 48).** Phase G built the grants; the
   gap now is that reinstating a member, or approving anything, is gated only by the
   controller-and-action check that covers the whole screen. This is small next to Phase H and
   is the half of "where authorised" that does not need row-level anything.
4. **Employment (26)**, still awaiting your decision, and **approval authority (33)**, which
   belongs with Module 05's plot approval chain (39–44) rather than here.
