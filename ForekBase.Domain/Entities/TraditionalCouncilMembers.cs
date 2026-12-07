// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 12:25 PM
// Purpose:         Defines the TraditionalCouncilMembers Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// One person's membership of one traditional council.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is an <b>appointment</b>, not a person. Who the member is comes from
    /// <see cref="CommunityMember"/> wherever the council has appointed a registered
    /// resident, which is Module 03 requirements 2 and 3: the particulars are recorded once,
    /// where they belong, and the membership points at them. <see cref="FullName"/>,
    /// <see cref="LastName"/> and <see cref="IDNumber"/> on this record are for the other
    /// case - someone appointed to the council who is not on the residents' register - and
    /// the service refuses to let both sources be filled at once, because two accounts of
    /// one person's name disagree sooner or later.
    /// </para>
    /// <para>
    /// <see cref="Name"/> is the resolved display name, written by the service from whichever
    /// source applies. It is a cache so that lists and searches do not have to join, and
    /// nothing outside the service may set it.
    /// </para>
    /// </remarks>
    [Table("CouncilMembers", Schema = "MasterData")]
    public class TraditionalCouncilMembers : IEntity
    {
        /// <summary>
        /// Gets or sets the unique identifier for the membership.
        /// </summary>
        [Key]
        public Guid Id { get; set; }

        /// <summary>Gets or sets the council the member belongs to.</summary>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// Gets or sets the registered community member who holds this membership, if any.
        /// </summary>
        /// <remarks>
        /// Requirement 2. Null for a member who is not on the residents' register, in which
        /// case this record carries their particulars itself.
        /// </remarks>
        public Guid? CommunityMemberId { get; set; }

        /// <summary>Gets or sets the council this membership is on.</summary>
        public TraditionalCouncil TraditionalCouncil { get; set; }

        /// <summary>Gets or sets the resident who holds this membership.</summary>
        public CommunityMember CommunityMember { get; set; }

        /// <summary>
        /// Gets or sets the member's given name, for a member who is not a registered resident.
        /// </summary>
        /// <remarks>Null whenever <see cref="CommunityMemberId"/> is set. Requirement 3.</remarks>
        [MaxLength(100)]
        public string? FullName { get; set; }

        /// <summary>
        /// Gets or sets the member's surname, for a member who is not a registered resident.
        /// </summary>
        [MaxLength(100)]
        public string? LastName { get; set; }

        /// <summary>
        /// Gets or sets the member's identification number, for a member who is not a
        /// registered resident.
        /// </summary>
        /// <remarks>
        /// Requirement 5. Held to the same rules as every other person record in the system,
        /// through <c>PersonValidation</c>, and a passport is accepted for a foreign national.
        /// </remarks>
        [MaxLength(32)]
        public string? IDNumber { get; set; }

        /// <summary>
        /// Gets or sets the council's own reference for this membership.
        /// </summary>
        /// <remarks>
        /// Requirement 5's "alternative identification reference", and the third key
        /// requirement 62 searches on. Generated on registration and unique within a tenant,
        /// so it can be quoted on a letter or a membership card.
        /// </remarks>
        [MaxLength(32)]
        public string MembershipReference { get; set; }

        /// <summary>
        /// Gets or sets the date the member was appointed or elected.
        /// </summary>
        /// <remarks>Requirement 12.</remarks>
        public DateTime AppointmentDate { get; set; }

        /// <summary>
        /// Gets or sets the date the member's term of office commenced.
        /// </summary>
        /// <remarks>Requirement 13.</remarks>
        public DateTime? TermStart { get; set; }

        /// <summary>
        /// Gets or sets the date the member's term of office expires.
        /// </summary>
        /// <remarks>
        /// Requirements 13 and 51. A term with no end date is open-ended and never expires;
        /// one with an end date in the past has expired whether or not anyone said so, which
        /// is why the service derives that on read rather than waiting to be told.
        /// </remarks>
        public DateTime? TermEnd { get; set; }

        /// <summary>
        /// Gets or sets the authority that appointed or recognised the member.
        /// </summary>
        /// <remarks>Requirement 14.</remarks>
        [MaxLength(256)]
        public string? AppointingAuthority { get; set; }

        /// <summary>
        /// Gets or sets the reference of the appointment instrument - a resolution number, a
        /// letter reference, a notice.
        /// </summary>
        /// <remarks>
        /// Requirement 15's reference. The supporting documentation it also names needs
        /// document upload, which this system does not have yet.
        /// </remarks>
        [MaxLength(128)]
        public string? AppointmentReference { get; set; }

        /// <summary>
        /// Gets or sets the member's standing on the council.
        /// </summary>
        /// <remarks>
        /// Requirement 49, which names Active, Suspended, Resigned, Retired, Term Expired,
        /// Removed and Deceased. <see cref="eAppointmentStatus"/> already carries all seven
        /// (its <c>Dismissed</c> is the specification's "Removed") and is what
        /// <c>Chief</c> and <c>Councillor</c> use, so this reuses it rather than adding a
        /// second enum that would have to be kept in step.
        /// </remarks>
        public eAppointmentStatus MembershipStatus { get; set; } = eAppointmentStatus.Active;

        /// <summary>
        /// Gets or sets additional notes or remarks about the membership.
        /// </summary>
        [MaxLength(1000)]
        public string? Notes { get; set; }

        /// <summary>
        /// Gets or sets the member's substantive position on the council.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Requirement 8. Still authoritative for the member's <b>substantive</b> seat, and
        /// still backed by the filtered unique index that enforces requirement 20. Phase C
        /// deliberately left this alone: that guarantee was proved in Phase B, and moving it
        /// onto a configurable row would have meant giving up a database-level guarantee for
        /// a service-level check, because a filtered index cannot read another table.
        /// </para>
        /// <para>
        /// What Phase C added is <see cref="Positions"/>, for the additional and acting
        /// positions a member may also hold (requirements 19, 39, 40). The substantive seat is
        /// mirrored there too, so additional and acting holdings are checked against it in one
        /// place. The service writes this column and that mirror row together.
        /// </para>
        /// <para>
        /// A position added after deployment has no enum member. Such a position can only be
        /// held as an additional one, and the screens read its real name from
        /// <see cref="CouncilMemberPosition"/> - which is why the configurable table carries
        /// <see cref="CouncilPosition.LegacyOrdinal"/>, to say which of the seeded positions
        /// maps onto which enum member.
        /// </para>
        /// </remarks>
        public eTraditionalCouncilMemberPosition Position { get; set; }

        /// <summary>
        /// Gets or sets how the member came to hold their seat.
        /// </summary>
        /// <remarks>
        /// Requirement 10. Elected, appointed, designated or ex officio - a distinction the
        /// record could not make at all, so every member looked the same however they got
        /// there.
        /// </remarks>
        public eCouncilAppointmentType AppointmentType { get; set; }

        /// <summary>
        /// Gets or sets the method through which the member was appointed or elected.
        /// </summary>
        /// <remarks>
        /// Requirement 11, and distinct from <see cref="AppointmentType"/>: the type says
        /// which of the four routes it was, this says how it was actually done - "elected at
        /// the community meeting of 12 March 2024", "nominated by the ward committee". Free
        /// text, because the routes a council uses are not a list anyone can close.
        /// </remarks>
        [MaxLength(256)]
        public string? AppointmentMethod { get; set; }

        /// <summary>Gets or sets the positions this member holds, or has held.</summary>
        /// <remarks>Requirements 19, 39 and 40. The substantive one is cached on
        /// <see cref="Position"/>.</remarks>
        public ICollection<CouncilMemberPosition> Positions { get; set; }
            = new List<CouncilMemberPosition>();

        /// <summary>Gets or sets the responsibilities given to this member in particular.</summary>
        /// <remarks>
        /// Requirement 18. Their position's own responsibilities (requirement 24) are not
        /// here - they hang off <see cref="CouncilPosition"/>, because they belong to the
        /// position rather than the person.
        /// </remarks>
        public ICollection<CouncilResponsibility> Responsibilities { get; set; }
            = new List<CouncilResponsibility>();

        /// <summary>
        /// Gets or sets the village this membership is associated with on the council.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Requirement 7, and deliberately <b>not</b> a copy of where the member lives. A
        /// registered resident's residential village is a required column on
        /// <see cref="CommunityMember"/> and stays there, which is requirement 3. This is the
        /// village the member is associated with <i>on the council</i> - the one they were
        /// drawn from or speak for - and the two are different facts: a member who moves house
        /// does not thereby stop representing the village that appointed them.
        /// </para>
        /// <para>
        /// Optional, because a council may associate its members with wards instead, or with
        /// nowhere in particular. The village must belong to this membership's council; the
        /// service enforces that, because a member of one council associated with another
        /// council's village is not a thing that can be true.
        /// </para>
        /// </remarks>
        public Guid? VillageId { get; set; }

        /// <summary>Gets or sets the village this membership is associated with.</summary>
        public Village Village { get; set; }

        /// <summary>
        /// Gets or sets the section or traditional ward within the village.
        /// </summary>
        /// <remarks>
        /// Requirement 7's finer grain. Meaningless without <see cref="VillageId"/>, and the
        /// service refuses a section whose village is not the one named - the section already
        /// knows which village it belongs to, so the two can be checked against each other
        /// rather than trusted.
        /// </remarks>
        public Guid? VillageSectionId { get; set; }

        /// <summary>Gets or sets the section this membership is associated with.</summary>
        public VillageSection VillageSection { get; set; }

        /// <summary>
        /// Gets or sets the municipal ward this membership is associated with.
        /// </summary>
        /// <remarks>
        /// Requirement 7's third kind of place, and a municipal one rather than a traditional
        /// one. The ward must be among the council's own municipal wards, which
        /// <see cref="TraditionalCouncilMunicipalWard"/> records; otherwise a member could be
        /// put in a ward their council has nothing to do with.
        /// </remarks>
        public Guid? WardId { get; set; }

        /// <summary>Gets or sets the municipal ward this membership is associated with.</summary>
        public Ward Ward { get; set; }

        /// <summary>
        /// Gets or sets the Traditional Council Office this member is based at.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Requirement 25. Both ends existed and there was no join at all. The office must
        /// belong to this membership's council.
        /// </para>
        /// <para>
        /// This is an <b>association</b>, not employment. Requirement 26 asks that the two be
        /// distinguished, and there is still no employment record anywhere in the system to
        /// distinguish from - so the distinction is made here only in that this column says
        /// what it is and nothing more.
        /// </para>
        /// </remarks>
        public Guid? TraditionalCouncilOfficeId { get; set; }

        /// <summary>Gets or sets the office this member is based at.</summary>
        public TraditionalCouncilOffice TraditionalCouncilOffice { get; set; }

        /// <summary>
        /// Gets or sets the senior traditional leader who holds this membership.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Requirement 28. Nothing ever forbade a traditional leader also serving on the
        /// council, so it was possible - but the same person became two unrelated records and
        /// the system could not tell. This is the link that lets it tell, and it makes the
        /// leader's record the source of their name, exactly as
        /// <see cref="CommunityMemberId"/> does for a resident.
        /// </para>
        /// <para>
        /// At most one of this and <see cref="HeadsmanId"/> is set, and neither may be set
        /// alongside <see cref="CommunityMemberId"/> or the membership's own particulars: one
        /// person, one account of their name. The chief must be the council's own.
        /// </para>
        /// </remarks>
        public Guid? ChiefId { get; set; }

        /// <summary>Gets or sets the senior traditional leader who holds this membership.</summary>
        public Chief Chief { get; set; }

        /// <summary>
        /// Gets or sets the headman who holds this membership.
        /// </summary>
        /// <remarks>
        /// Requirement 28, the other kind of traditional leader. The headman must serve under
        /// the council's chief, which is the only relationship a headman has to a council.
        /// </remarks>
        public Guid? HeadsmanId { get; set; }

        /// <summary>Gets or sets the headman who holds this membership.</summary>
        public Headsman Headsman { get; set; }

        /// <summary>
        /// Gets or sets the system user account this member signs in with, or
        /// <see langword="null"/> when the member has no system access.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Requirement 29. Both ends existed - memberships here, accounts in
        /// <c>Authentication.UserAccount</c> - and there was no link at all, so the system
        /// could not say whether a member had access, and requirement 30 could not grant a
        /// role <i>to a member</i> because there was no account to grant it on.
        /// </para>
        /// <para>
        /// Null is the normal state and must stay cheap to be in: most members never sign in,
        /// and requirement 31 is satisfied by this column meaning nothing on its own. An
        /// account linked here is granted no roles by the act of linking.
        /// </para>
        /// <para>
        /// The account must be confined to this membership's council - that is Phase H's
        /// <c>UserAccount.TraditionalCouncilId</c> - and the service refuses to link one that
        /// is unconfined or confined elsewhere rather than quietly confining it, because
        /// confining an account is the one act that decides what a person can see and belongs
        /// on the screen that does it. <c>IX_CouncilMembers_UserAccount_Active</c> keeps one
        /// account from serving two current memberships at once.
        /// </para>
        /// </remarks>
        public Guid? UserAccountId { get; set; }

        /// <summary>Gets or sets the account this member signs in with.</summary>
        public Authentication.UserAccount UserAccount { get; set; }

        /// <summary>
        /// Gets or sets the member's own contact details, for a member who is not a
        /// registered resident.
        /// </summary>
        /// <remarks>
        /// Requirement 4. Null whenever <see cref="CommunityMemberId"/> is set - the
        /// resident's contact details are the resident's.
        /// </remarks>
        public ContactDetails ContactDetails { get; set; }

        /// <summary>
        /// Gets or sets the member's own residential address, for a member who is not a
        /// registered resident.
        /// </summary>
        /// <remarks>Requirement 6. Null whenever <see cref="CommunityMemberId"/> is set.</remarks>
        public Address Address { get; set; }

        /// <summary>
        /// Gets or sets how this membership came to be what it is.
        /// </summary>
        /// <remarks>Requirements 36 and 65. Appended to, never edited.</remarks>
        public ICollection<CouncilMembershipChange> Changes { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the member's resolved display name.
        /// </summary>
        /// <remarks>
        /// Written by the service from the community member when there is one, and from this
        /// record's own particulars when there is not. It was previously typed into the
        /// registration form by hand, beside the community member dropdown, which is exactly
        /// the duplication requirement 3 forbids.
        /// </remarks>
        [MaxLength(200)]
        public string Name { get; set; }

        /// <summary>
        /// The user who recorded the membership.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// When the membership was recorded.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The user who last changed the membership.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// When the membership was last changed.
        /// </summary>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Whether this is a current membership.
        /// </summary>
        /// <remarks>
        /// Follows <see cref="MembershipStatus"/> and is maintained by the service: false once
        /// the standing ends the membership. Keeping the two in step is what frees a person's
        /// identification number for a later membership, because the uniqueness indexes are
        /// filtered on the status.
        /// </remarks>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for the membership record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
