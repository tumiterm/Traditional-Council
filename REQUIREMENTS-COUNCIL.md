# Module 02: Traditional Council — requirements traceability

Specification received 2026-11-29. Assessed against the code as at commit `143a33e`
(Module 01 Phase A).

**Status key** — `Done`: works, and I have exercised it or it was verified in an earlier slice.
`Partial`: something real is there but the requirement is not met as written; the gap is stated.
`Missing`: nothing in the codebase serves it.

**Last updated** after Phase B, council identity, which closed requirements 2, 3, 4, 44, 46 and
47, and repaired 5 (recorded as done, but the date was being discarded). Phase A, the
jurisdiction work, closed 9 and 22.

| | Count | Share |
| --- | --- | --- |
| Done | 16 | 32% |
| Partial | 15 | 30% |
| Missing | 19 | 38% |

More is half-built here than in Module 01, and less is finished. The council record, its members,
its office, its chief and its villages all exist with services, controllers and views. What is
missing is everything that makes the council an *administering body* rather than a row:
committees, meetings, resolutions, policies, configuration, leadership history, consolidated
views and reporting.

---

## The structural finding

**A council exists twice in this system, and the two are not connected.**

| | `Tenant` (`Authentication` schema) | `TraditionalCouncil` (`MasterData` schema) |
| --- | --- | --- |
| What it is | The isolation boundary. Every tenant-scoped row carries its `TenantId`. | The domain record: chief, villages, office, municipality, logo. |
| Has | `Name` (uniquely indexed), `ContactEmail`, `Status` (Active/…), `Settings`, product keys, `RowVersion` | Everything in requirements 1–17 |
| Lacks | Any domain detail | Any link to the tenant it lives in, and any status beyond `IsActive` |

Requirements 46 to 49 are about the `Tenant`. Requirements 1 to 17 are about the
`TraditionalCouncil`. Nothing says the two are the same council, and nothing stops one tenant
holding two `TraditionalCouncil` rows — which would quietly break requirement 44 and make
"the council's villages" ambiguous.

**This should be settled before much else is built on it.** Either the two become one record, or
`TraditionalCouncil` gains a real one-to-one relationship with its `Tenant` and a unique
constraint enforcing it. I would not guess which; it is a question about how the product is sold
(one council per licence, or several).

---

## 1. Registration and identity

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 1 | Register a new Traditional Council | **Done** | `AddTraditionalCouncilAsync`, with list and detail views. |
| 2 | Generate or assign a unique reference number | **Done** | `ReferenceNumber`, unique per tenant by index. Assigned where the council has one, generated as `TC-0001` otherwise. Fixed once assigned, so it is safe to quote. *Phase B.* |
| 3 | Official name **and alternative name** | **Done** | `AlternativeName`, shown on both screens and matched by the list search. *Phase B.* |
| 4 | Official recognition or establishment reference | **Done** | `RecognitionReference` and `RecognitionDate`, separate from `EstablishedDate` — a council usually exists customarily long before the state writes it down. *Phase B.* |
| 5 | Date established | **Done** | `EstablishedDate`. It was collected by the form and then **discarded**: the service set `DateTime.UtcNow` regardless, so every council was recorded as established on the day it was captured. Fixed and editable. *Phase B.* |
| 6 | Province, district municipality and local municipality | **Partial** | `Province` (enum) and `MunicipalityId` (a real foreign key) are there. `District` is a free, nullable string that duplicates `Municipality.DistrictName` — two places to hold the same fact, which will disagree. |
| 7 | Geographical jurisdiction | **Missing** | `Region` and `Area` are free strings. No boundary. The beacon approach built for plot boundaries in Phase A would transfer directly if a mapped jurisdiction is wanted. |

## 2. Jurisdiction structure

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 8 | Register multiple villages under its jurisdiction | **Done** | |
| 9 | Register multiple **sections or wards within a village** | **Done** | `VillageSection`, with `eVillageSectionType` recording whether the council calls it a section, a traditional ward or a zone. Deliberately separate from `Ward`, the municipal electoral ward, whose boundaries are drawn by the municipality and need not agree. |
| 10 | Register and manage multiple council offices | **Partial** | The model contradicts itself: `TraditionalCouncilOffice.TraditionalCouncilId` allows many, while `TraditionalCouncil.Office` is a **single** navigation. One of the two is wrong. |
| 11 | Designate a primary administrative office | **Missing** | No flag. Once 10 is fixed this is the same filtered-unique-index shape as the primary plot occupant. |

## 3. Contact and branding

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 12 | Physical address, postal address and contact information | **Partial** | The council has a `Contact`; the office has an `Address` and `ContactDetails`. Nothing distinguishes a physical from a postal address. |
| 13 | Upload logo, **letterhead** and **official stamp** | **Partial** | `Logo` only, as a string. No letterhead, no stamp. `ImageUpload` from the Headsmen slice is the groundwork, but it still writes into `wwwroot`, which is served before authorisation — a stamp image in a public folder is worse than a logo there. |
| 14 | Configure branding and official document templates | **Missing** | `Tenant.Settings` is an unstructured `string` and nothing reads it. See the deferral note below. |

## 4. Leadership and membership

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 15 | Associate the recognised traditional leader | **Done** | `ChiefId`, and the service refuses a chief already attached to another council. |
| 16 | Record changes in traditional leadership | **Missing** | Changing `ChiefId` overwrites it. There is no leadership history, so "who was chief in 2019" cannot be answered — which matters for any historical plot allocation or resolution. |
| 17 | Register and manage council members | **Done** | `TraditionalCouncilMembers` with service, controller and views. |
| 18 | Manage its organisational structure | **Partial** | `eTraditionalCouncilMemberPosition` covers Member, Chairperson, Deputy Chairperson, Secretary, Treasurer and Elder. There is no hierarchy, and **nothing stops two people holding the same position at once** — the same single-holder rule the plot module needed, unenforced here. |
| 19 | Establish committees and subcommittees | **Missing** | |
| 20 | Assign responsibilities to committees | **Missing** | |
| 21 | Register and manage headmen and headwomen | **Done** | Built in slice 5. |
| 22 | Assign headmen to their **villages, sections or wards** | **Done** | `HeadmanJurisdiction`: village always set, section optional and null meaning the whole village, several rows per headman. A village may have any number of headmen, and a headman any number of villages or sections. `Village.HeadsmenId` is gone, backfilled into jurisdictions. |

## 5. Views across the jurisdiction

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 23 | View all community members under its jurisdiction | **Partial** | The member list is tenant-scoped, so in practice it shows the council's members — but by tenant, not by council. If a tenant ever holds two councils, it is wrong. |
| 24 | View all families and households | **Partial** | `Family` has an entity, repository, service, controller and two views — but they are *search* and *detail*, not a jurisdiction listing. `Family` also does not implement `IEntity`, so it carries no audit columns. |
| 25 | View all plots under its jurisdiction | **Partial** | Same caveat as 23. |

## 6. Configuration

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 26 | Configure plot types and allocation requirements | **Missing** | `ePlotType` is a compiled enum. A council cannot add one without a code change and a deployment. |
| 27 | Configure applicable levies, fees and charges | **Missing** | `eLevy` is a compiled enum too, and `Levy` rows reference it. Same problem, and it is the one most likely to bite: councils set their own fees. |
| 28 | Configure levy amounts, frequencies and **effective dates** | **Partial** | `Levy` has `Amount`, `IsRecurring` and `Frequency`. No effective dates, so changing a fee rewrites history — last year's charge becomes this year's amount. |
| 29 | Configure approval workflows | **Missing** | See the deferral note below. |
| 30 | Configure banking and payment information | **Missing** | PayFast credentials are application-wide in configuration, not per council. For a multi-council deployment every council's money would go to one merchant account. |
| 31 | Upload and manage policies, resolutions and governing documents | **Missing** | |

## 7. Meetings and resolutions

**All 3 missing.** There is no meeting, agenda, attendance, minute or resolution entity. The
`Hearing` entity is not reusable — it belongs to a disciplinary `Dispute` and carries a
`DisputeId`.

| # | Requirement | Status |
| --- | --- | --- |
| 32 | Schedule council meetings | **Missing** |
| 33 | Capture agendas, attendance, minutes and resolutions | **Missing** |
| 34 | Assign responsibilities arising from resolutions | **Missing** |

## 8. Communication

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 35 | Communicate announcements to villages, leaders and members | **Partial** | `SystemNotification`, `SmtpEmailSender` and `WinSmsMessageSender` all exist and are registered. **No feature uses any of them**, and the one notification handler subscribes to an event nothing publishes. The plumbing is there; there is no announcement surface and nothing has ever sent a message. |

## 9. Consolidated views and reporting

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 36 | Consolidated financial information | **Partial** | The levy and payment module works, with receipts and PayFast verified. Nothing consolidates it at council level. |
| 37 | Consolidated dispute information | **Missing** | `Dispute` is a disciplinary record against a member, not a community dispute register, and has no council view. |
| 38 | Consolidated projects and service delivery | **Partial** | `Project` and `ProjectSubcontractor` exist with services. No council-level consolidation. |
| 39 | Demographic statistics across villages | **Missing** | |
| 40 | Generate and export reports in PDF and Excel | **Missing** | No Excel library is referenced. PDF is being replaced. |

## 10. User management

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 41 | Manage users and their permissions | **Partial** | `AuthController` has `GetAllUsers`, `GetUserById`, `AssignRoles` and `PreviewPermissions`, over a real permission model. But **roles are platform-wide** — `Role` and `RolePermission` are on the tenant exemption list — so a council cannot define its own roles, only assign the platform's. |
| 42 | Activate and deactivate system users | **Missing** | `UserAccount.IsActive` exists and is used to count licensed seats. Nothing toggles it. |

## 11. Integrity, lifecycle, isolation and audit

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 43 | Prevent unauthorised changes to council information | **Partial** | Endpoint-level permissions only; no row-level authorisation anywhere in the application. |
| 44 | Prevent duplicate council registrations | **Done** | Three unique indexes now back the service's checks: `(TenantId, Name)`, `(TenantId, ReferenceNumber)` and `ChiefId`. The checks stay for the readable message; the indexes close the race. *Phase B.* |
| 45 | Maintain a history of significant changes | **Missing** | `ModifiedBy` and `ModifiedOn` record the last change only. Nothing records what changed or what it was before. |
| 46 | Activate, suspend or deactivate a council | **Done** | `eCouncilStatus` (Active, Suspended, Deactivated) with `StatusChangedOn` and `StatusReason`, a `SetStatusAsync` service operation and three actions on the profile screen. A reason is required to suspend or deactivate. `IsActive` is kept in step. *Phase B.* |
| 47 | Retain historical records on deactivation | **Done** | `DeleteTraditionalCouncilAsync` no longer calls the repository's soft delete — whose only mutation is commented out, so it reported success and changed nothing. It is a status change now. *Verified: after deactivation the council's 2 villages, 3 headman jurisdictions and 2 village sections were all still present.* The repository defect itself remains for the other five services — see the audit. *Phase B.* |
| 48 | Each council's data isolated from others | **Partial** | Marked Done on a false premise, and corrected here. Shadow `TenantId`, global query filters and insert stamping are all real and verified — but a **tenant is not a council**. One tenant holds several councils, so tenant isolation separates *customers* and said nothing about one council reading another's records inside the same tenant. Phase H is the real mechanism: a council conjunct on the global query filter, plus a save-time refusal. It now covers Module 03's entities, the council itself, villages, village sections, residents and ward declarations. What is still outside it: plots and everything hanging off them (Module 01), chiefs and headmen, and the council positions, which are per tenant by design. |
| 49 | Prevent officials accessing another council's information | **Partial** | Same correction, same mechanism, same remainder. A confined official now cannot read another council's register, villages, sections or residents by any route, including one that names no council. They can still reach that council's *plots*. |
| 50 | Complete audit trail of significant activities | **Partial** | Every row carries actor and timestamp for create and last-modify, and the council's own audit columns are now written from the signed-in user rather than left as `"System"`. `TraditionalCouncil` implements `IEntity` as of Phase B; `Family` still does not. No change history and no record of reads. |

---

## What I would skip, and why

You said to skip anything not feasible. Three I would not build as written:

1. **Requirement 29, configurable approval workflows.** A general workflow engine — states,
   transitions, conditions, assignees, all editable by a council — is a product in itself, and
   it would swallow this module. What the specification actually needs behind it is narrower:
   plot applications, transfers and yard burials each need a named approver role and whether a
   headman recommendation is required. I would build **configurable approval chains per process
   type** (who approves, in what order, is a recommendation required) and not a workflow engine.
   If that is too narrow, say so and I will scope the engine properly as its own module.

2. **Requirement 14, official document templates.** Template editing is a second product.
   Branding — logo, letterhead, stamp, colours — is reasonable and is what the tenant UI you
   mentioned earlier would cover. I would do branding and leave templates as fixed layouts that
   take the branding, revisiting only if councils genuinely need to edit layouts themselves.

3. **Requirement 40, Excel export** — feasible, but it needs a library decision. ClosedXML is
   free and the obvious choice; I will not add a dependency without you saying so.

Everything else in the fifty is buildable.

---

## Proposed build order

| Phase | Covers | Reqs | Why here |
| --- | --- | --- | --- |
| **A. Jurisdiction structure** — *done* | A village section entity; headmen assigned to sections; the Village-to-Headsman relationship fixed | 9, 22, and Module 01's 3, 25, 85, 88, 91 | **Start here.** It is the one piece of work that pays off in both modules: it closes two council requirements and unblocks five plot ones, including the jurisdictional access control that gets more expensive the longer it waits. |
| **B. Council identity** — *done* | Reference number, alternative name, recognition reference, the duplicate indexes, the `Tenant` relationship, council status and real deactivation | 2, 3, 4, 44, 46, 47, and the structural finding | Settles what a council *is* before more hangs off it. The structural finding is answered rather than built: a council and a tenant are different things and the shadow `TenantId` already links them — see the audit. |
| **C. Offices and branding** | Multiple offices with a primary, physical and postal addresses, logo, letterhead and stamp, uploads moved out of `wwwroot` | 10, 11, 12, 13 | Small, self-contained, and the upload fix is a live privacy issue. |
| **D. Leadership and structure** | Leadership history, single-holder rule per position, committees and subcommittees with responsibilities | 16, 18, 19, 20 | |
| **E. Meetings and resolutions** | Meetings, agendas, attendance, minutes, resolutions, assigned actions | 32, 33, 34, and 31 for governing documents | Depends on D for committees. |
| **F. Configuration** | Council-defined plot types and levies, levy effective dates, banking details, approval chains | 26, 27, 28, 29 (narrowed), 30 | Turning two compiled enums into council-owned data is the bulk of this. |
| **G. Jurisdiction views** | Council-scoped member, family, household and plot listings | 23, 24, 25 | Cheap once A has fixed the structure. |
| **H. Consolidated views and reporting** | Financial, dispute, project and demographic consolidation; exports | 36, 37, 38, 39, 40 | Last, because it reports on everything above. |
| **I. Users and audit** | User activation, council-scoped roles, change history, audit completeness | 41, 42, 43, 45, 50 | Can run alongside; 43 depends on A. |

### Recommendation

**Phase A.** It is the only item on either module's list that unblocks work in both, and it is
the thing I have now been wrong about twice. Before I build it I need one answer, because the
specification allows two readings of requirement 22:

- A headman is assigned to a **section**, and a village with one headman simply has one section.
- Or a headman may be assigned to a **village, a section, or a ward** — three different things,
  any of which can be their jurisdiction.

The first is simpler and I would recommend it. The second is what the words say.
