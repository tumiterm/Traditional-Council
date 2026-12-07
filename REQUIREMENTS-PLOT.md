# Module 01: Plot Management — requirements traceability

Specification received 2026-11-29. Assessed against the code as at commit `4b1f386`
("Fix the Plot slice"), which is the end of feature slice 8.

**Status key** — `Done`: works and I have exercised it over HTTP. `Partial`: something real is
there but the requirement is not met as written; the gap is stated. `Missing`: nothing in the
codebase serves it.

**Last updated** after the headman jurisdiction work, which closed requirement 3. Before that, Phase A. It closed requirements 4, 6, 8, 12 and 13, and moved 3 and 11 forward without closing them.

| | Count | Share |
| --- | --- | --- |
| Done | 23 | 23% |
| Partial | 17 | 17% |
| Missing | 60 | 60% |

Read that honestly: the plot module as it stands is a **plot register with an occupancy list**.
Everything that makes it a land administration system — applications, approvals, transfers,
succession, disputes, certificates, plot-level finance, reporting, and jurisdictional access
control — does not exist yet. The eight slices of work so far made the register correct and safe;
they did not make it complete, and the specification is mostly about the parts that are absent.

---

## 1. Registration and core plot data

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 1 | Register a new plot | **Done** | `PlotService.AddPlotAsync`, `/Plot/Manage`. |
| 2 | Assign a unique plot number or reference | **Done** | Typed number kept, or derived from the village code; unique within the village by index. |
| 3 | Associate a plot with a village, ward **and responsible headman** | **Done** | Village required, ward optional. The headman is derived from the village through `HeadmanJurisdiction`, and is a list because a village may have several - one over the whole village, others over its sections. `Village.HeadsmenId` is gone. **One caveat:** `Plot` does not record which section it sits in, so where a village has several headmen the plot screens name all of them rather than the one responsible. Narrowing that is what requirement 91 will need.
| 4 | Capture plot size, **dimensions**, **location** and description | **Done** | `Size`, `LengthMetres`, `WidthMetres`, `LocationDescription` and `Description`, all editable. Location is kept separate from description: one is how to find the plot, the other is about the plot. |
| 5 | Specify the plot type | **Done** | `ePlotType`: Residential, Agricultural, Communal, Commercial, Other. |
| 6 | Capture geographical coordinates and boundaries | **Done** | `Latitude` and `Longitude` on the plot, refused unless captured as a pair, with a map link derived the same way `Village.GoogleMapsUrl` is. The boundary is an ordered list of beacons in `PlotBoundaryPoint` — a surveyor hands over numbered beacons, which is what a council records, and a `geography` polygon would have meant NetTopologySuite in every project. Three beacons minimum, fifty maximum, renumbered from one on save. |
| 7 | Upload supporting documents, photographs and survey diagrams | **Missing** | `PlotDocument` has a table and a service, and **nothing can create a row**: no `IFormFile` anywhere in the plot code, no controller action, no view. `eDocumentType` only has Affidavit, SalesLetter, TransferLetter — no photograph, no survey diagram. |
| 8 | Update existing plot information | **Done** | `Views/Plot/Edit.cshtml`. The plot number and the status are deliberately read-only there: the number is the plot’s identity within its village, and the status follows allocation and reservation, which have their own actions. |
| 9 | Register historically allocated and occupied plots | **Partial** | A back-dated occupancy works (verified with a 2024 start date), but it takes two steps because a new plot is forced to Vacant with no holder, and there is nowhere to record the original allocation date or the leader who approved it. |
| 10 | Prevent duplicate plot registrations | **Done** | Service check plus `IX_Plot_VillageId_PlotNumber` unique. |

## 2. Status and availability

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 11 | View available, allocated, **reserved**, **occupied** and disputed plots | **Partial** | `Reserved` is appended to `ePlotStatus` (appended, never inserted — the value is stored as its ordinal). **Occupied is derived**, not stored: a plot can be allocated to a rights holder who does not live on it, and holding that as a second status would give two fields that can disagree, which is the drift slice 8 had to fix. Still outstanding: nothing sets `UnderDispute`, which waits on the dispute module. |
| 12 | Reserve a plot for a prospective applicant | **Done** | Only a vacant, active plot; the member must be active and living; an end date is required and capped at a year, because a reservation without one holds a plot out of circulation indefinitely. Recorded in plot history. Allocating a reserved plot to anyone but the member it is held for is refused by name; allocating it to that member consumes the reservation. |
| 13 | Release a reserved plot back into availability | **Done** | Returns the plot to Vacant, clears the reservation and records the release in history. Lapsed reservations are **not** released automatically — there is no scheduled job, and silently freeing a plot someone is waiting on is worse than showing it as lapsed, which the list does. |

## 3. Plot applications

**All 11 missing.** There is no `PlotApplication` entity, service, controller or view anywhere in
the codebase.

| # | Requirement | Status |
| --- | --- | --- |
| 14 | A community member must be able to apply for a plot | **Missing** |
| 15 | An official must be able to apply on behalf of a member | **Missing** |
| 16 | Verify applicant identity, community membership and eligibility | **Missing** |
| 17 | Capture the applicant's intended use | **Missing** |
| 18 | Applicant submits supporting documentation | **Missing** |
| 19 | Generate a unique plot application reference number | **Missing** |
| 20 | Capture applicable application fees | **Missing** |
| 21 | Identify whether an applicant has existing plots or pending applications | **Missing** |
| 22 | Applicant tracks their application status | **Missing** |
| 23 | Request additional information from an applicant | **Missing** |
| 24 | Applicant withdraws a pending application | **Missing** |

Two notes. Requirement 14 and 22 imply a **self-service surface for community members**, which
the application does not have in any module — every screen today is a council-side screen behind
the council's own sign-in. That is an architectural decision, not a feature. And requirement 16's
"verify identity" can lean on `PersonValidation`, which already validates RSA ID numbers with the
Luhn check digit.

## 4. Review and approval

**All 6 missing.** The pattern to copy is the yard-burial approval workflow built in slice 7
(`YardBurialApprovalService` + queue screen): pending queue, decision with a required reason on
refusal, decision-maker and timestamp recorded separately from the audit columns, one decision
per subject enforced by a unique index.

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 25 | Headman reviews applications within their jurisdiction | **Missing** | Blocked on requirement 3 and 91. |
| 26 | Headman recommends approval or rejection | **Missing** | A recommendation is distinct from a decision; needs its own field, not a reuse of the status. |
| 27 | Chief or authorised official approves or declines | **Missing** | |
| 28 | Record the outcome of meetings relating to applications | **Missing** | `PlotAllocation`, the dead entity I deleted in slice 8, had `IsCommunityApproved` and `CommunityMeetingDate` — someone had thought about this. |
| 29 | Require a reason when an application is declined | **Missing** | |
| 30 | Notify applicants of the outcome | **Missing** | `SmtpEmailSender` and `WinSmsMessageSender` exist and are registered, but **no feature uses either**. `SystemNotificationService` subscribes to a `LandAssignedEvent` that **nothing ever publishes**, and its handler files the notification under the title "Levy Payment" and drops the plot number (it calls `string.Format` with a format string that has no placeholder). Three defects in a handler that never runs. |

## 5. Allocation

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 31 | Allocate an available plot to an approved applicant | **Partial** | A member can be assigned as the Owner occupant, which allocates the plot. There is no application to allocate *from*, so "approved applicant" cannot be honoured. |
| 32 | Link a plot to an existing registered community member | **Done** | |
| 33 | Capture the allocation date and applicable allocation fees | **Partial** | The occupancy start date serves as the allocation date. **No fee field anywhere.** |
| 34 | Identify the leader or official responsible for approving an allocation | **Missing** | `CreatedBy` records who *captured* it, which is not who *approved* it. |
| 35 | Prevent conflicting or duplicate allocations | **Done** | `IX_PlotOccupant_PlotId_Primary` (filtered unique) and `IX_PlotOccupant_PlotId_CommunityMemberId` (unique). |
| 36 | Automatically update the plot's status after allocation | **Done** | Verified: one `SaveChanges` writes occupant, history, transaction and plot status. |
| 37 | Generate and print a plot allocation certificate | **Missing** | No plot certificate view. IronPDF is the renderer and **its trial key has expired**, so no PDF can be produced at all until that is bought or replaced — this blocks 37, 54, 80, 81 and 90. |

## 6. Rights holders and occupancy

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 38 | Identify the current recognised rights holder | **Done** | Primary occupant, mirrored on `Plot.CommunityMemberId`. |
| 39 | Associate a family or household with a plot | **Missing** | `CommunityMember` has a `FamilyId`; nothing connects a family to a plot. |
| 40 | Register multiple occupants against a single plot | **Done** | |
| 41 | Distinguish rights holder, family member, tenant and other occupant | **Partial** | `ePlotOccupantRole` is Owner, Dependent, Tenant, Inherited. No "Other", and Inherited is refused by the service because succession is unspecified. Also note the spec's language — "recognised plot rights holder", not "owner" — and requirement 100: the enum calls it Owner, which is the conflation that requirement warns against. |
| 42 | Add or remove occupants without affecting the allocation | **Done** | Verified: ending a non-primary occupancy leaves the allocation intact; ending the primary releases the plot, which is correct. |
| 43 | Capture occupancy commencement and end dates | **Done** | |
| 44 | View all plots associated with a particular community member | **Missing** | No service method and no screen. |
| 45 | View historical plot allocations and occupants | **Partial** | `PlotHistory` rows are written on allocation and release and are correct — **nothing reads them.** `PlotHistoryService` has two read methods and no action behind either. |

## 7. Transfers and succession

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 46 | Rights holder initiates a transfer request | **Missing** | |
| 47 | Transfer plot rights, subject to approvals | **Missing** | `ePlotTransactionType` names Transfer, Sale, Inheritance, Dispute, Merge and Subdivision. **Nothing creates any of them** — the only transaction ever written is an Assignment, as a side effect of allocating. |
| 48 | Capture the reason for a transfer | **Missing** | |
| 49 | Process succession following the death of a rights holder | **Missing** | The death report slice already records a death and marks the member deceased — the trigger exists; the succession consequence does not. |
| 50 | Capture supporting documentation for transfers and succession | **Missing** | Blocked on requirement 7. |
| 51 | Capture applicable transfer fees | **Missing** | |
| 52 | Authorised leader or official approves or declines transfers | **Missing** | |
| 53 | Retain the previous rights holder's information after transfer | **Partial** | `PlotHistory` and `PlotTransaction.FromOwnerId` are shaped to hold exactly this, and would, if transfers existed. |
| 54 | Generate a transfer confirmation document | **Missing** | Blocked on IronPDF. |

## 8. Plot levies and payments

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 55 | Associate applicable levies with a plot | **Missing** | **No finance entity has a `PlotId`.** Levies attach to a community member (`CommunityMemberLevy`), not to land. This is the single largest schema gap in the module: plot-based charges are a different billing subject, and they must survive a transfer (requirement 63) while a member-based charge does not. |
| 56 | Identify the member responsible for plot levies | **Partial** | The rights holder is known; nothing ties a charge to that role. |
| 57 | View outstanding plot levies and fees | **Missing** | |
| 58 | Record payments against plot-related charges | **Partial** | Payments work against member levies (slice 2, PayFast verified end to end) — not against a plot. |
| 59 | Generate payment receipts | **Partial** | Receipts exist and work, for member levies. |
| 60 | View the complete payment history for a plot | **Missing** | |
| 61 | Process authorised exemptions, adjustments and reversals | **Missing** | |
| 62 | Prevent duplicate levy charges for the same billing period | **Missing** | `CommunityMemberLevy` has a `DueDate` and a **non-unique** index on `(CommunityMemberId, LevyId)`. There is no billing-period column, so the same charge can be raised any number of times. This is a defect in the existing finance module, not only a plot gap. |
| 63 | Retain historical financial records when a plot is transferred | **Missing** | |

## 9. Plot disputes

**All 10 missing.** There is a `Dispute` entity in the `Legal` schema, but it is a **disciplinary**
record — offence description, date summoned, hearing date, verdict, disciplinary action, against a
community member. It has no plot, no parties, no category and no evidence. It is not a starting
point for this; a plot dispute needs its own entity.

| # | Requirement | Status |
| --- | --- | --- |
| 64 | Register a dispute against a plot | **Missing** |
| 65 | Capture the parties involved | **Missing** |
| 66 | Categorise disputes (Boundary, Allocation, Occupancy, Succession…) | **Missing** |
| 67 | Upload supporting evidence | **Missing** |
| 68 | Assign a dispute to the relevant leader or official | **Missing** |
| 69 | Clearly indicate when a plot is under dispute | **Missing** |
| 70 | Restrict conflicting allocations and transfers while unresolved | **Missing** |
| 71 | Capture hearings, meetings and decisions | **Missing** |
| 72 | Resolve and close a dispute | **Missing** |
| 73 | View the complete dispute history for a plot | **Missing** |

Requirement 69 is nearly free — `ePlotStatus.UnderDispute` already exists and nothing sets it.
Requirement 70 is the one with teeth: it has to block the allocation and transfer paths, which
means it must land before or with them, not after.

## 10. Surrender and cancellation

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 74 | Record the voluntary surrender of a plot | **Missing** | |
| 75 | Flag potentially abandoned plots for investigation | **Missing** | |
| 76 | Initiate cancellation of an allocation, subject to lawful procedure | **Partial** | Ending the primary occupancy releases the plot — but with no notice, no reason, no approval and no procedure. As the spec puts it, "subject to lawful procedures and approvals": today it is one button. |
| 77 | Capture reasons, notices and supporting evidence for cancellations | **Missing** | |
| 78 | Return a plot to availability once surrender or cancellation completes | **Partial** | The release works and is verified; the process in front of it does not exist. |
| 79 | Deactivate a plot without losing its historical records | **Done** | Verified, and refused while the plot has occupants. |

## 11. Certificates and documents

**All 4 missing**, and all blocked on IronPDF's expired licence plus requirement 7.

| # | Requirement | Status |
| --- | --- | --- |
| 80 | Generate confirmation of recognised allocation or occupancy | **Missing** |
| 81 | Reprint previously issued certificates | **Missing** |
| 82 | Retrieve all historical documentation for a plot | **Missing** |
| 83 | Maintain a record of issued, replaced and cancelled certificates | **Missing** |

Requirement 83 is worth calling out: it means certificates are themselves records with a
lifecycle, not just generated output. The burial certificate in the community module is generated
on demand and not recorded anywhere — the same gap, already live.

## 12. Search, profile and reporting

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 84 | Search by plot number, member name or ID number | **Partial** | The plot list has a **client-side** search box over the rendered rows. Unpaged, so it searches only what was already sent, and the whole register is sent. |
| 85 | Filter by village, ward, headman, type and status | **Partial** | Client-side chips for ward, type and status. No village filter, no headman filter (requirement 3). |
| 86 | Consolidated plot profile | **Missing** | `GetPlotByIdAsync` loads the graph; no screen reads it. The list has an expandable row with a handful of fields. |
| 87 | View the total number of registered plots | **Done** | Metric tile. |
| 88 | Plot statistics per village, ward and headman | **Missing** | |
| 89 | View pending applications, allocations and transfer requests | **Missing** | |
| 90 | Export registers and reports in PDF and Excel | **Missing** | No Excel library is referenced at all. PDF blocked on IronPDF. The plot list has client-side CSV and JSON buttons, which is not what was asked for. |

## 13. Access control, integrity and audit

| # | Requirement | Status | Notes |
| --- | --- | --- | --- |
| 91 | Headmen administer only plots in their authorised jurisdictions | **Missing** | **There is no row-level authorisation anywhere in the application.** Authorisation is per endpoint (`ControllerAction` + `RolePermission`), which answers "may this role call this action", never "may this user touch this row". Blocked on requirement 3. |
| 92 | Officials access only their own Traditional Council's plots | **Missing** | Marked Done on a false premise, and corrected here. What was built and verified is *tenant* isolation, and a tenant is not a council: one tenant holds several councils, so an official of one council still sees every plot in the tenant. Phase H built the real mechanism — a council conjunct on the global query filter and a save-time refusal — and `Plot` is not in it. `Plot.VillageId` is required and a village now carries its council, so this is the same denormalised column and central stamp the residents' register got, applied to the plot register. That is Module 01's own slice, not a line in a dictionary: plots have occupants, transactions and history hanging off them, and each of those needs the same treatment or the scoping has a hole. |
| 93 | Community members access only their own plot information | **Missing** | No member-facing surface exists. |
| 94 | Prevent unauthorised approval of applications, allocations, transfers, cancellations | **Partial** | The endpoint permission machinery is in place and would cover these actions — the actions do not exist. |
| 95 | Prevent simultaneous conflicting allocations of the same plot | **Done** | Enforced in the database, so two concurrent requests cannot both win. |
| 96 | Prevent permanent deletion of historical plot records | **Partial** | Every service deactivates rather than deletes, and deactivating a plot with occupants is refused. But the cascade paths from `Plot` to its children are still `Cascade`, so a delete that reaches the row would take the history with it, and nothing prevents a direct database delete. |
| 97 | Maintain a complete audit trail of significant activities | **Partial** | `IEntity` carries created/modified actor and timestamp on every row, and `PlotHistory` records allocation and release. Nothing records an *update*, a deactivation, or who read what. "Complete" is not met. |
| 98 | Record who performed each activity and when | **Done** | For everything that exists. Verified: the signed-in user is stamped on the occupant, history, transaction and plot rows of a single assignment. |
| 99 | Prevent unauthorised access to another council's records | **Missing** | Same correction as 92: the mechanism cited was tenant isolation, which separates customers rather than councils. |
| 100 | Distinguish customary land rights, allocation, occupancy and registered legal ownership | **Missing** | The module has one `Status` enum and one `Owner` role, which conflate all four. This is the deepest requirement in the list: it is a modelling decision that shapes everything above it, and it should be settled **before** transfers and succession are built, because those are precisely the operations where the four come apart. |

---

## Proposed build order

Ordered by dependency first, then value. Each phase is a slice in the established sense: entity,
service, controller, view, migration, verified over HTTP, documented.

| Phase | Covers | Reqs | Why here |
| --- | --- | --- | --- |
| **A. Core plot data** | Headman link, coordinates and boundaries, dimensions and location, Reserved and Occupied statuses, reserve/release, plot edit screen, historical allocation capture | 3, 4, 6, 8, 9, 11, 12, 13, 69 | Cheap, and four later phases are blocked on the headman link and the status set. Reserve/release falls out of the status work. |
| **B. Rights taxonomy** | Settle requirement 100: separate customary rights, allocation, occupancy and legal ownership; split the Owner role; add "Other" | 41, 100 | A modelling decision that changes the shape of C through G. Deciding it after building transfers means rebuilding them. |
| **C. Jurisdictional authorisation** | Row-level scoping by headman and by village; member self-service identity | 91, 93, 94 | Retrofitting row-level scoping across ten new screens is far more work than building them with it. It has to precede the approval screens, because "headmen review applications within their jurisdiction" *is* this requirement. |
| **D. Documents** | Upload for documents, photographs and survey diagrams; widen `eDocumentType`; move uploads out of `wwwroot`; document retrieval | 7, 82 | Applications, transfers, disputes and certificates all attach documents. Also closes the live defect that uploads land in a publicly served folder. |
| **E. Applications and approval** | The whole application lifecycle and the approval chain | 14–30, 89 | The largest block, 18 requirements. Reuses the yard-burial approval pattern. |
| **F. Allocation completion** | Allocate from an approved application, allocation fees, approving official, allocation certificate | 31, 33, 34, 37, 80 | Depends on E for "approved applicant" and on the PDF decision for the certificate. |
| **G. Transfers and succession** | Transfer requests, approvals, succession on death, fees, confirmation document | 46–54 | Depends on B, D, E. Succession hooks into the death report slice. |
| **H. Disputes** | Dispute register, parties, categories, evidence, assignment, hearings, resolution, and the allocation/transfer block | 64–73 | Requirement 70 blocks F and G, so if disputes are likely in the first release this moves earlier. |
| **I. Surrender and cancellation** | Voluntary surrender, abandonment flagging, lawful cancellation with notices | 74–78 | |
| **J. Plot finance** | `PlotLevy`, charges that survive transfer, outstanding balances, receipts, exemptions and reversals, billing-period uniqueness | 55–63 | Also fixes the existing duplicate-charge defect in the finance module. |
| **K. Reporting and certificates** | Server-side search and filters, consolidated plot profile, statistics, PDF and Excel export, certificate lifecycle | 81, 83, 84–88, 90 | Last, because it reports on everything the earlier phases create. |
| **L. Audit completeness** | Audit every significant activity, not only allocation; restrict cascades | 96, 97 | Can run alongside any phase. |

### Two decisions needed before much of this can start

1. **PDF rendering.** IronPDF's trial has expired, so nothing can produce a document today. Five
   requirements depend on it. Buy a licence, or replace it — QuestPDF is free for this use and
   would not need a key.
2. **Community member self-service.** Requirements 14, 22 and 93 need members to sign in and see
   their own records. Nothing in the application does this today. It is a separate surface with
   its own authentication and authorisation story, and it is a bigger decision than any one phase.

### My recommendation

Start with **A**, then **B**, then **C** — in that order, and before anything in E onwards. A is
quick and unblocks the filters and statistics; B and C are the two that get much more expensive
the later they are done. If disputes are expected in the first release, move **H** ahead of F.
