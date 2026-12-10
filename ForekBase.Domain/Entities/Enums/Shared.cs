// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/12/2025 14:13 PM
// Purpose:         Defines the Shared Class

#region Usings
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities.Enums
{
    #region AddressType
    public enum eAddressType
    {
        Postal, Residential
    }

    #endregion
    #region Appointment Status
    public enum eAppointmentStatus
    {
        Active,         // Currently in office and performing duties
        Suspended,      // Temporarily removed or not allowed to perform duties
        Retired,        // Stepped down due to age, health, or service completion
        Deceased,       // Passed away
        Dismissed,      // Permanently removed from office (e.g., for misconduct)
        Resigned,       // Voluntarily stepped down
        [Display(Name = "Awaiting Approval")]
        AwaitingApproval, // Appointment proposed but not yet confirmed
        Acting,         // Serving temporarily in the role (e.g., interim chief)
        Disputed,       // Ap

        /// <summary>
        /// The term of office has run out.
        /// </summary>
        /// <remarks>
        /// Added for Module 04 requirement 29, which names it among the statuses a councillor
        /// must have. It is the one status that follows from a date rather than a decision -
        /// a term with an end date in the past has expired whether or not anyone said so - so
        /// the councillor service derives it on read instead of waiting to be told.
        /// <para>
        /// Appended at the end on purpose: these are persisted as integers, and inserting it
        /// anywhere else would silently renumber every stored status.
        /// </para>
        /// </remarks>
        [Display(Name = "Term Expired")]
        TermExpired,

        /// <summary>
        /// Named as a leader but not yet officially recognised by the responsible authority.
        /// </summary>
        /// <remarks>
        /// Module 05 requirement 76. Distinct from <see cref="AwaitingApproval"/>, which is
        /// an appointment proposed inside the council: this one is a leader already serving
        /// in practice while the province has yet to issue recognition, which is a common
        /// and sometimes lengthy state for a traditional leader.
        /// <para>
        /// Appended, like TermExpired: the values are persisted as their ordinals.
        /// </para>
        /// </remarks>
        [Display(Name = "Pending Recognition")]
        PendingRecognition
    }

    #endregion
    #region Councillor Change Type
    /// <summary>
    /// What a recorded councillor change was about.
    /// </summary>
    /// <remarks>
    /// Ward changes are deliberately absent: CouncillorWard records those with effective
    /// dates already, and two accounts of one fact disagree sooner or later.
    /// </remarks>
    public enum eCouncillorChangeType
    {
        /// <summary>The councillor's standing changed - suspended, resigned, and so on.</summary>
        Status,

        /// <summary>The councillor changed party, or became an independent.</summary>
        [Display(Name = "Political Affiliation")]
        PoliticalAffiliation
    }
    #endregion
    #region Chief Change Type
    /// <summary>
    /// What a recorded change to a traditional leader was about.
    /// </summary>
    public enum eChiefChangeType
    {
        /// <summary>The leader's standing changed - suspended, retired, and so on.</summary>
        Status,

        /// <summary>The leader's official traditional title changed.</summary>
        [Display(Name = "Official Title")]
        Title
    }
    #endregion
    #region Headsman Change Type
    /// <summary>
    /// What kind of change a <c>HeadsmanChange</c> row records.
    /// </summary>
    /// <remarks>
    /// Ordinals are stored, so append only - never insert.
    /// </remarks>
    public enum eHeadsmanChangeType
    {
        /// <summary>The headman's standing changed - suspended, retired, and so on.</summary>
        Status,

        /// <summary>The headman was appointed. Written once, when the record is created.</summary>
        Appointment,

        /// <summary>
        /// A jurisdiction the headman held was released, because their tenure ended.
        /// </summary>
        Jurisdiction,
    }
    #endregion
    #region Succession Status
    /// <summary>
    /// Where a named successor stands.
    /// </summary>
    /// <remarks>
    /// Requirement 73 turns on this: a proposed successor and a recognised one are not the
    /// same thing, and conflating them is how a disputed succession becomes a fact in the
    /// record.
    /// </remarks>
    public enum eSuccessionStatus
    {
        /// <summary>Put forward by the royal house or family, not yet recognised.</summary>
        Proposed,

        /// <summary>Officially recognised by the responsible authority.</summary>
        Recognised,

        /// <summary>Not taken forward.</summary>
        Declined,

        /// <summary>Contested, and not settled.</summary>
        Disputed
    }
    #endregion
    #region Burial Plot Status
    public enum eBurialPlotStatus
    {
        Available, Reserved, Sold 
    }

    #endregion
    #region Burial Preference
    public enum eBurialPreference
    {
        Cemetery, Home,
        [Display(Name = "Private Farm")]
        PrivateFarm, 
        Other
    }

    #endregion
    #region BurialSection

    /// <summary>
    /// Represents BurialSection.
    /// </summary>
    public enum eBurialSection
    {
        Child, Adult, VIP
    }

    #endregion
    #region Burial Type
    public enum eBurialType
    {
        Standard,
        Cremation,
        Exhumation,
        [Display(Name = "Pauper Burial")]
        PauperBurial,
        Reburial, Tombstone
    }

    #endregion
    #region Business Type
    public enum eBusinessType
    {
        Individual, Partnership,
        [Display(Name = "Joint Venture")]
        JointVenture,
        [Display(Name = "Private Corporation")]
        PrivateCorporation,
        [Display(Name = "Government Corporation")]
        GovernmentCorporation,
        [Display(Name = "Non-Profit Organization")]
        NonProfit
    }

    #endregion
    #region Cemetery Type
    public enum eCemeteryType
    {
        Public,Private, Tribal,
        [Display(Name = "Faith-Based")]
        FaithBased
    }

    #endregion
    #region Culture
    public enum eCulture
    {
        Zulu, Xhosa, Sotho, Tswana, Venda, Tsonga, Ndebele, Swati, Afrikaner, Khoisan
    }
    #endregion
    #region Cultural Ceremony

    /// <summary>
    /// The sixteen ceremony types that were once a column on an event.
    /// </summary>
    /// <remarks>
    /// <para>
    /// No longer stored. An event points at a <c>CulturalCeremonyType</c> row, because this
    /// list could only be added to by deploying a build, could not be reordered without moving
    /// every stored event, and was in no position to say which ceremonies a particular council
    /// actually holds. See <see cref="CulturalCeremonyRules"/> for the standard list that
    /// replaced it, and for what was wrong with this one.
    /// </para>
    /// <para>
    /// Kept because it is the identity of those sixteen rows: every member appears exactly once
    /// in <c>CulturalCeremonyRules.SeededCeremonies</c>, each seeded row records its ordinal in
    /// <c>LegacyOrdinal</c>, and the migration that moved events across joins the two. Do not
    /// add members - add a row, or let a council add its own.
    /// </para>
    /// </remarks>
    public enum eCulturalCeremonyType
    {
        Initiation,
        Wedding,
        UmkhosiWokweshwama,
        Umhlanga, uMemulo,
        DombaDance,
        XigubuXibelani,
        Incwala,
        BasothoMoshoeshoeDay,
        SanKhoiTraditionalCeremonies,
        HarvestCelebration,
        RoyalInstallation,
        ClanMeeting,
        ConflictResolution,
        Memorial,
        Other
    }
    #endregion
    #region Cultural Significance
    public enum eCulturalSignificance
    {
       High, Medium, Low
    }
    #endregion
    #region CouncillorType
    public enum eCouncillorType
    {
        [Display(Name = "Ward-Councillor")]
        WardCouncillor,
        [Display(Name = "PR-Councillor")]
        PRCouncillor
    }
    #endregion
    #region DocumentType
    public enum eDocumentType
    {
        Affidavit,
        SalesLetter,
        TransferLetter
    }
    #endregion
    #region EmploymentStatus
    public enum eEmploymentStatus
    {
        Unknown = 0,
        [Display(Name = "Employed Full-Time")]
        EmployedFullTime = 1,
        [Display(Name = "Employed Part-Time")]
        EmployedPartTime = 2,
        Absconded = 3,
        Retired = 4,
        [Display(Name = "Laid-Off")]
        LaidOff = 5,
        Terminated = 6,
    }
    #endregion
    #region EventStatus
    public enum eEventStatus
    {
        Scheduled,
        Postponed,
        Cancelled,
        Rescheduled,
        Moved,

        /// <summary>
        /// The event has taken place.
        /// </summary>
        /// <remarks>
        /// Appended rather than inserted in its natural place, because these are stored as the
        /// integers the order gives them and renumbering would move every event already in the
        /// register. CulturalEvent's own summary has always offered "Scheduled, Completed,
        /// Cancelled" as the example statuses; Completed was the one that did not exist, so a
        /// ceremony that had been held could only be left standing as though it were still to
        /// come - which also made RequiresAttendanceTracking a flag with nothing to close.
        /// </remarks>
        Completed
    }
    #endregion
    #region Facility
    public enum eFacility
    {
        [Display(Name = "Open Dermacation")]
        OpenDermacation,
        Stalls, Other
    }
    #endregion
    #region Frequency
    public enum eFrequency
    {
        Monthly,
        [Display(Name = "Bi-Monthly")]
        BiMonthly,
        Annually,
        [Display(Name = "Once-Off")]
        OnceOff
    }
    #endregion
    #region Gender
    public enum eGender
    {
        Male,
        Female,
        Other
    }

    #endregion
    #region Grade
    public enum eGrade
    {
        [Display(Name = "No Formal Schooling")]
        NoFormalSchooling,
        Grade1, Grade2, Grade3, Grade4, Grade5, Grade6, Grade7, Grade8, Grade9, Grade10, Grade11, Grade12
    }

    #endregion
    #region InitiationStatus
    public enum eInitiationStatus
    {
        /// <summary>
        /// The school has registered but has not yet been reviewed.
        /// </summary>
        Pending,

        /// <summary>
        /// The school has been approved and can perform initiations.
        /// </summary>
        Approved,

        /// <summary>
        /// The school was rejected by the admin during review.
        /// </summary>
        Rejected,

        /// <summary>
        /// The school was previously approved but has now been suspended.
        /// </summary>
        Suspended
    }

    #endregion
    #region InitiationOutcomes
    public enum eInitiationOutcomes
    {
        Pending, Successful, Fatality
    }

    #endregion
    #region Language
    public enum eLanguage
    {
        Setswana, Sepedi, Sesotho, IsiZulu, XiTsonga, IsiNdebele, TsiVhenda, IsiXhosa, IsiSwati
    }
    #endregion
    #region Levy
    public enum eLevy
    {
        [Display(Name = "Annual Community Levy")]
        AnnualCommunityLevy,
        [Display(Name = "Child Burial Plot Fee")]
        ChildBurialPlot,
        [Display(Name = "Adult Burial Plot Fee")]
        AdultBurialPlot,
        [Display(Name = "Funeral Contribution Fee")]
        FuneralContribution,
        [Display(Name = "VIP Burial Plot Fee")]
        VIPBurialPlot,
        [Display(Name = "Circumcision Fee")]
        CircumcisionFee,
        [Display(Name = "Traditional Court / Dispute Resolution Fee")]
        TribalCourtFee,
        [Display(Name = "Cattle or Livestock Grazing Fee")]
        CattleGrazing,
        [Display(Name = "Land Allocation Fee")]
        LandAllocation,
        [Display(Name = "Business or Stall Fee")]
        BusinessStall,
        [Display(Name = "Traditional Ceremony Contribution Fee")]
        Traditional,
        [Display(Name = "Spaza Shop Permit Fee")]
        SpazaPermit,
        [Display(Name = "Hawker Permit Fee")]
        HawkerPermit,
        [Display(Name = "Spaza Shop Permit Renewal Fee")]
        SpazaShopPermitRenewal,
        [Display(Name = "Hawker Permit Renewal Fee")]
        HawkerPermitRenewal,
        [Display(Name = "Emergency Management Services Fee")]
        EmergencyManagent,
        [Display(Name = "Plot Transfer Fee")]
        PlotTransferFee,
        General, Other
    }
    #endregion
    #region MunicipalityCategory

    /// <summary>
    /// Represents the different categories of municipalities in South Africa.
    /// </summary>
    public enum eMunicipalityCategory
    {
        Metropolitan,
        District,
        Local
    }

    #endregion
    #region NotificationChannel
    public enum eNotificationChannel
    {
        Email,
        SMS,
        Both
    }

    #endregion
    #region OffenceDegree

    /// <summary>
    /// Represents the different categories of municipalities in South Africa.
    /// </summary>
    public enum eOffenceDegree
    {
        NotSerious,
        Local
    }

    #endregion
    #region OpportunityType

    /// <summary>
    /// Represents opportunity types.
    /// </summary>
    public enum eOpportunityType
    {
        Apprenticeship,Internship,Bursary,Learnership,Employment,Contractor, Subcontractor
    }

    #endregion
    #region Payment Type
    public enum ePaymentType
    {
        Cash, EFT, Card, Mobile
    }

    #endregion
    #region Payment Status

    /// <summary>
    /// Lifecycle of a payment record.
    /// </summary>
    /// <remarks>
    /// Added because payments taken through a gateway were previously written straight to
    /// the ledger and the levy marked paid <i>before</i> the payer was redirected to
    /// PayFast. Abandoning the checkout left a levy recorded as settled with no money
    /// received. A gateway payment is now recorded as <see cref="Pending"/> and only
    /// becomes <see cref="Completed"/> once PayFast confirms it.
    /// </remarks>
    public enum ePaymentStatus
    {
        /// <summary>Recorded, awaiting confirmation from the payment gateway.</summary>
        Pending = 0,

        /// <summary>Money received and confirmed. Only these settle a levy.</summary>
        Completed = 1,

        /// <summary>The gateway reported the payment as failed.</summary>
        Failed = 2,

        /// <summary>The payer abandoned the payment.</summary>
        Cancelled = 3,

        /// <summary>Reversed after the fact. Kept for audit; does not settle a levy.</summary>
        Voided = 4,
    }

    #endregion
    #region Permissions
    public enum ePermission : int
    {
        None = 0,
        View = 1 << 0,
        Create = 1 << 1,
        Edit = 1 << 2,
        Delete = 1 << 3,
        Export = 1 << 4
    }

    #endregion
    #region Plot Occupant Role
    public enum ePlotOccupantRole
    {
        Owner, Dependent, Tenant, Inherited
    }

    #endregion
    #region Plot Transaction Type
    public enum ePlotTransactionType
    {
        Assignment,
        Transfer,
        Sale,
        Inheritance,
        Dispute,
        Merge,
        Subdivision
    }

    #endregion
    #region Plot Status
    public enum ePlotStatus
    {
        Vacant,
        Assigned,
        UnderDispute,
        InTransfer,
        Sold,
        Archived,

        // Appended, never inserted: the value is stored as its ordinal, so putting
        // Reserved anywhere but the end would silently reinterpret every existing row.
        Reserved
    }

    #endregion
    #region Plot Type
    public enum ePlotType
    {
        Residential,
        Agricultural,
        Communal,
        Commercial,
        Other
    }

    #endregion
    #region Political Affiliations
    public enum ePartyAffiliation
    {
        ANC,DA, EFF, COPE, IFP, MK, PA, GoodParty, AlJamaAh,PAC,ACDP,None
    }

    #endregion
    #region Product Key Status
    public enum eProductKeyStatus
    {
        Unused,
        Active,
        Expired,
        Revoked
    }
    #endregion
    #region Product Key Activation Code
    public enum eProductKeyActivationCode
    {
        Success,
        NotFound,
        TenantMismatch,
        Revoked,
        AlreadyActive,
        Expired
    }


    #endregion
    #region Project Status
    public enum eProjectStatus
    {
        Planned, InProgress, Completed, Cancelled
    }

    #endregion
    #region Provinces
    public enum eProvince
    {
        [Display(Name = "Eastern Cape")]
        EasternCape,
        [Display(Name = "Free-State")]
        FreeState,
        Gauteng,
        KwaZuluNatal,
        Limpopo,
        Mpumalanga,
        [Display(Name = "Northern Cape")]
        NorthernCape,
        [Display(Name = "North West")]
        NorthWest,
        [Display(Name = "Western Cape")]
        WesternCape

    }
    #endregion
    #region QuestionType
    public enum QuestionType
    {
        MultipleChoice,
        Rating,
        OpenText
    }

    #endregion
    #region QualificationStatus
    public enum eStatus
    {
        [Display(Name = "Not Applicable")]
        NotApplicable,
        Completed,
        Pending,
        Incomplete
    }

    #endregion
    #region Race
    public enum eSouthAfricanRace
    {
        [Display(Name = "Black-African")]
        BlackAfrican,
        Coloured,
        [Display(Name = "Indian Or Asian")]
        IndianOrAsian,
        White,
        Other
    }

    #endregion
    #region Relationship
    public enum eRelationshipType
    {
        Unknown = 0,
        Spouse = 1,
        Child = 2,
        Parent = 3,
        Sibling = 4,
        Friend = 5,
        [Display(Name = "Legal Representative")]
        LegalRepresentative = 6,
        Organization = 7,
        Other = 99
    }

    #endregion
    #region Role
    public enum eRole
    {
        None, Basic, Headsmen, Chief, InitiationLeader, ProjectManager, Admin, SuperAdmin, 
    }

    #endregion
    #region Service Provider Status
    public enum eServiceProviderOperationStatus
    {
        Submitted,
        Pending,
        Active,
        Suspended
    }

    #endregion
    #region Service Provider Type
    public enum eServiceProviderType
    {
        Consulting, Legal, IT, Construction, Financial, Personal, Funerals,
        [Display(Name = "Spaza Shop Trading")]
        SpazaShop,
        [Display(Name = "Hawking/Street Vendor Trading")]
        Hawking
    }

    #endregion
    #region Target Audience
    public enum eTargetAudience
    {
        WholeCommunity,
        Elders,
        Women,
        Men,
        Youth,
        Children,
        ChiefsAndLeaders,
        InvitedGuests,
        Other
    }
    #endregion
    #region Traditional Council Status
    /// <summary>
    /// The administrative standing of a traditional council.
    /// </summary>
    /// <remarks>
    /// Distinct from <see cref="eTenantStatus"/>, which is the standing of the paying
    /// subscription. A council can be suspended by the provincial department while its
    /// subscription is current, and a tenant can lapse while the council it belongs to is
    /// perfectly lawful. Neither state implies the other.
    /// </remarks>
    public enum eCouncilStatus
    {
        /// <summary>Recognised and operating.</summary>
        Active = 0,

        /// <summary>Temporarily barred from operating; the record stays and can be reactivated.</summary>
        Suspended = 1,

        /// <summary>No longer operating. Historical records are retained and read-only.</summary>
        Deactivated = 2
    }
    #endregion
    #region Target Tenant Status
    public enum eTenantStatus
    {
        Active,
        Suspended,
        Deleted // Soft delete for auditing
    }
    #endregion
    #region Titles
    public enum eTitle
    {
        Mr, Miss, Ms, Ps, Dr, Sir, King, Chief, Regent, Kgoshi, Inkosi, Kgoshigadi, Inkhosi,
        Hosi,
    }
    #endregion
    #region Traditional Members Positions
    /// <summary>
    /// Specifies the possible positions for a Traditional Council Member.
    /// </summary>
    public enum eTraditionalCouncilMemberPosition
    {
        /// <summary>
        /// Represents a generic council member.
        /// </summary>
        /// <remarks>
        /// The specification calls this an Ordinary Council Member; the display name says so.
        /// The member name is kept because it is the stored ordinal 0 of every existing row.
        /// </remarks>
        [Display(Name = "Ordinary Council Member")]
        Member,

        /// <summary>
        /// Represents the Chairperson of the Traditional Council.
        /// </summary>
        Chairperson,

        /// <summary>
        /// Represents the Deputy Chairperson of the Traditional Council.
        /// </summary>
        [Display(Name = "Deputy Chairperson")]
        DeputyChairperson,

        /// <summary>
        /// Represents the Secretary of the Traditional Council.
        /// </summary>
        Secretary,

        /// <summary>
        /// Represents the Treasurer of the Traditional Council.
        /// </summary>
        Treasurer,

        /// <summary>
        /// Represents the Elder of the Traditional Council.
        /// </summary>
        /// <remarks>
        /// Not named by the Module 03 specification, and kept because rows already hold it.
        /// Treated as a position several people may hold at once.
        /// </remarks>
        Elder,

        /// <summary>
        /// Represents the Deputy Secretary of the Traditional Council.
        /// </summary>
        /// <remarks>
        /// Module 03 requirement 9 names it and the enum did not have it, so a council could
        /// not record the person it had actually appointed.
        /// <para>
        /// Appended at the end on purpose: these are persisted as integers, and inserting it
        /// in its natural place beside the Secretary would silently renumber Treasurer and
        /// Elder in every stored row.
        /// </para>
        /// </remarks>
        [Display(Name = "Deputy Secretary")]
        DeputySecretary,
    }
    #endregion
    #region Council Appointment Type
    /// <summary>
    /// How a council member came to hold their seat.
    /// </summary>
    /// <remarks>
    /// Requirement 10. Ordinals are stored, so append only - never insert.
    /// </remarks>
    public enum eCouncilAppointmentType
    {
        /// <summary>Chosen by a vote of the community or a body representing it.</summary>
        Elected,

        /// <summary>Appointed by a senior traditional leader or other authority.</summary>
        Appointed,

        /// <summary>
        /// Designated to the council by another structure that holds the right to send a
        /// member - a ward committee or a recognised organisation, for instance.
        /// </summary>
        Designated,

        /// <summary>
        /// Holds the seat by virtue of another office, not by election or appointment to this
        /// council. The seat follows the office, so it ends when that office does.
        /// </summary>
        [Display(Name = "Ex Officio")]
        ExOfficio,
    }
    #endregion
    #region Council Term Filter
    /// <summary>
    /// Which members a register listing should show, by the state of their term of office.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirement 63 asks that the register be filterable by term. A term is not a stored
    /// state - it is two dates - so this is a question asked of those dates rather than a
    /// column, and it is deliberately not an <c>eAppointmentStatus</c>: a member whose term
    /// has run out is still Active until somebody records otherwise, which is the whole point
    /// of requirement 51.
    /// </para>
    /// <para>
    /// Not stored anywhere, so these ordinals may be reordered safely - unlike every other
    /// enum in this file.
    /// </para>
    /// </remarks>
    public enum eCouncilTermFilter
    {
        /// <summary>Every member, whatever their term.</summary>
        [Display(Name = "Any term")]
        Any = 0,

        /// <summary>A term with an end date that has not yet been reached.</summary>
        [Display(Name = "Term running")]
        Running = 1,

        /// <summary>A term whose end date has passed, whether or not anybody noticed.</summary>
        [Display(Name = "Term expired")]
        Expired = 2,

        /// <summary>
        /// A membership with no end date at all, which is a decision rather than an omission
        /// and is worth being able to list on its own.
        /// </summary>
        [Display(Name = "Open-ended")]
        OpenEnded = 3,

        /// <summary>A membership with no term start recorded.</summary>
        [Display(Name = "No term recorded")]
        NotRecorded = 4,
    }
    #endregion
    #region Council Composition Compliance
    /// <summary>
    /// Which requirement of a council's composition a finding is about.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirement 67. Each member names one check run against the council's recorded
    /// requirements, so a finding can be labelled and the same check can be pointed at from a
    /// screen without matching on its wording.
    /// </para>
    /// <para>
    /// Not stored anywhere - findings are computed on every read, never saved - so these
    /// ordinals may be reordered safely, unlike most of this file.
    /// </para>
    /// </remarks>
    public enum eCouncilComplianceCheck
    {
        /// <summary>The number of serving members against the determined size.</summary>
        [Display(Name = "Council size")]
        Size = 0,

        /// <summary>The share of serving members who are women.</summary>
        [Display(Name = "Women's representation")]
        Women = 1,

        /// <summary>The share of serving members holding their seat by election.</summary>
        [Display(Name = "Elected members")]
        Elected = 2,

        /// <summary>Whether every village of the council has a member answering for it.</summary>
        [Display(Name = "Village representation")]
        VillageRepresentation = 3,

        /// <summary>Whether the senior traditional leader holds a seat.</summary>
        [Display(Name = "Senior traditional leader's seat")]
        SeniorTraditionalLeaderSeat = 4,

        /// <summary>Whether the single-occupant positions are filled.</summary>
        [Display(Name = "Office bearers")]
        SingleOccupantPositions = 5,
    }

    /// <summary>
    /// How firmly a composition finding is established by the records.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The distinction requirement 67 turns on, and the reason its wording is "identify
    /// potential non-compliance" rather than "identify non-compliance". A council whose
    /// members' genders are half unrecorded cannot be told it falls short of a gender
    /// threshold - the missing half might all be women. It can be told that its records do
    /// not show the threshold being met, which is a different statement and leads to a
    /// different action: capture the data, rather than appoint somebody.
    /// </para>
    /// <para>
    /// <see cref="Breach"/> is therefore reserved for a shortfall that holds even when every
    /// unrecorded member is counted in the council's favour. Anything the records merely fail
    /// to establish is <see cref="Unestablished"/>.
    /// </para>
    /// <para>Not stored. Safe to reorder.</para>
    /// </remarks>
    public enum eCouncilComplianceSeverity
    {
        /// <summary>
        /// The requirement is not met, and no missing record could change that.
        /// </summary>
        [Display(Name = "Not met")]
        Breach = 0,

        /// <summary>
        /// The records do not show the requirement being met, but they are incomplete enough
        /// that it may yet be.
        /// </summary>
        [Display(Name = "Cannot be confirmed")]
        Unestablished = 1,
    }
    #endregion
    #region Council Membership Change Type
    /// <summary>
    /// What a recorded change to a council membership was about.
    /// </summary>
    /// <remarks>
    /// Module 03 requirements 36 and 65. The membership record holds today's facts; the
    /// change record holds how they got there, which is what an appointment history is.
    /// </remarks>
    public enum eCouncilMembershipChangeType
    {
        /// <summary>The member's standing changed - suspended, resigned, and so on.</summary>
        Status,

        /// <summary>The member moved from one council position to another.</summary>
        Position,

        /// <summary>The member's term of office was renewed or extended.</summary>
        [Display(Name = "Term of Office")]
        Term,

        /// <summary>The membership was recorded for the first time.</summary>
        Appointment,
    }
    #endregion
    #region Tribes
    public enum eTribes
    {
        Xhosa,
        Zulu,
        Ndebele, Sotho, BaPedi, Tswana, Tsonga, Swazi, Venda, San, KhoiSan
    }

    #endregion
    #region Verdict
    public enum eVerdict
    {
        Started,
        Guilty,
        [Display(Name = "Not Guilty")]
        NotGuilty,
        [Display(Name = "Insufficient Evidence")]
        InsufficientEvidence,
        Dissolved,
        Other
    }

    #endregion
    #region Municipalities (Temporary)
    public enum eMunicipality
    {
        // Metropolitan Municipalities (Category A)
        CityOfCapeTown,
        CityOfJohannesburg,
        CityOfTshwane,
        Ekurhuleni,
        Ethekwini,
        NelsonMandelaBay,
        Mangaung,
        BuffaloCity,

        // Western Cape (Local Municipalities - Sample)
        Stellenbosch,
        Drakenstein,
        George,
        MosselBay,
        Overstrand,
        Theewaterskloof,

        // Gauteng (Local Municipalities - Sample)
        Midvaal,
        Emfuleni,
        Lesedi,
        MerafongCity,
        MogaleCity,

        // KwaZulu-Natal (Local Municipalities - Sample)
        Umhlathuze,
        uMngeni,
        uMlalazi,
        RayNkonyeni,
        Newcastle,

        // Eastern Cape (Local Municipalities - Sample)
        Makana,
        Ndlambe,
        Amahlathi,
        Kouga,
        Mbhashe,

        // Limpopo (Local Municipalities - Sample)
        Polokwane,
        Thulamela,
        Makhado,
        ModimolleMookgophong,
        BelaBela,

        // North West (Local Municipalities - Sample)
        Rustenburg,
        Mahikeng,
        Ditsobotla,
        Kgetlengrivier,
        Matlosana,

        // Free State (Local Municipalities - Sample)
        Matjhabeng,
        MalutiAPhofung,
        MangaungLocal, // Although Mangaung is a Metro, some list it as local
        Moqhaka,
        Metsimaholo,

        // Northern Cape (Local Municipalities - Sample)
        SolPlaatje,
        DawidKruiper,
        NamaKhoi,
        Kareeberg,
        Hantam,

        // Mpumalanga (Local Municipalities - Sample)
        Mbombela,
        SteveTshwete,
        Emalahleni,
        GovanMbeki,
        Bushbuckridge
    }

    #endregion
    #region YardBurial Approval Status
    public enum eYardBurialApprovalStatus
    {
        Pending,
        Approved,
        Rejected
    }

    #endregion

    #region Village Section Type

    /// <summary>
    /// What a council calls a subdivision of a village. The label varies by customary
    /// governance structure, so it is recorded rather than assumed.
    /// </summary>
    /// <remarks>
    /// <c>TraditionalWard</c> is <b>not</b> a municipal electoral ward. Municipal wards are the
    /// <c>Ward</c> entity, drawn by the municipality; a traditional ward is a subdivision of a
    /// village and the two do not necessarily share boundaries.
    /// </remarks>
    public enum eVillageSectionType
    {
        Section,

        [Display(Name = "Traditional Ward")]
        TraditionalWard,

        Zone,

        Other
    }

    /// <summary>
    /// A position held on a council committee or subcommittee.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 requirement 23 - designate committee chairpersons and other committee
    /// positions. Deliberately an enum and not a configurable table, which is the opposite of
    /// the decision Phase C made for <i>council</i> positions, so the difference is worth
    /// stating.
    /// </para>
    /// <para>
    /// Requirement 9 asks in so many words that the available council positions be
    /// configurable, and an enum cannot be - that is what kept 9 Partial until Phase C built
    /// the <c>CouncilPosition</c> table <b>and</b> the screen that makes a table worth having.
    /// Nothing asks for configurable committee positions. Building a second catalogue and a
    /// second maintenance screen nobody has asked for would be inventing work and then
    /// charging for it; four named positions in an enum is the whole of what 23 wants.
    /// </para>
    /// <para>
    /// If that changes, the move is the one Phase C already made and documented: a table, a
    /// screen, and the ordinals kept so stored rows stay readable. Appending to this enum is
    /// safe meanwhile; renumbering it is not, because the ordinals are stored.
    /// </para>
    /// </remarks>
    public enum eCommitteePosition
    {
        /// <summary>An ordinary member of the committee, of whom there may be many.</summary>
        [Display(Name = "Committee Member")]
        Member,

        /// <summary>The committee's chairperson. One at a time.</summary>
        Chairperson,

        /// <summary>The committee's deputy chairperson. One at a time.</summary>
        [Display(Name = "Deputy Chairperson")]
        DeputyChairperson,

        /// <summary>The committee's secretary. One at a time.</summary>
        Secretary,
    }

    #endregion
}
