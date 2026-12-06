// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    25/May/2025 17:05 PM
// Purpose:         Defines the TraditionalCouncilMember ViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Carries a council membership to and from the council member screens.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This replaces a view model that carried a whole <c>CommunityMember</c> entity, which
    /// the service then assigned straight onto the membership it was creating. A crafted post
    /// filling that property sent a <i>new</i> community member into the change tracker
    /// alongside the appointment - the same over-posting vector found on
    /// <c>TraditionalCouncilViewModel</c>. The entity is gone; only the identifier remains.
    /// </para>
    /// <para>
    /// <see cref="Name"/> is no longer posted either. The registration form used to ask for
    /// the member's name in a text box beside the community member dropdown, so the same
    /// person's name was stored twice and the two could disagree. The service resolves it.
    /// </para>
    /// </remarks>
    public record TraditionalCouncilMemberViewModel
    {
        /// <summary>Gets or sets the membership's identifier. Empty when registering.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the council the member belongs to.</summary>
        [Required(ErrorMessage = "A traditional council is required.")]
        [Display(Name = "Traditional Council")]
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>
        /// Gets or sets the registered community member being appointed, if any.
        /// </summary>
        [Display(Name = "Community Member")]
        public Guid? CommunityMemberId { get; set; }

        /// <summary>
        /// Gets or sets the given name of a member who is not a registered resident.
        /// </summary>
        [StringLength(100, ErrorMessage = "A first name cannot be longer than 100 characters.")]
        [Display(Name = "First Name(s)")]
        public string FullName { get; set; }

        /// <summary>
        /// Gets or sets the surname of a member who is not a registered resident.
        /// </summary>
        [StringLength(100, ErrorMessage = "A surname cannot be longer than 100 characters.")]
        [Display(Name = "Surname")]
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the identification number of a member who is not a registered resident.
        /// </summary>
        [StringLength(32, ErrorMessage = "An identification number cannot be longer than 32 characters.")]
        [Display(Name = "Identification Number")]
        public string IDNumber { get; set; }

        /// <summary>
        /// Gets or sets whether the member is a foreign national, so that the identification
        /// number is treated as a passport number.
        /// </summary>
        [Display(Name = "Foreign National")]
        public bool IsForeigner { get; set; }

        /// <summary>Gets or sets the title of a member who is not a registered resident.</summary>
        [Display(Name = "Title")]
        public eTitle Title { get; set; }

        /// <summary>Gets or sets the date the member was appointed or elected.</summary>
        [Display(Name = "Appointment / Election Date")]
        [DataType(DataType.Date)]
        public DateTime AppointmentDate { get; set; }

        /// <summary>Gets or sets the date the term of office commenced.</summary>
        [Display(Name = "Term Start")]
        [DataType(DataType.Date)]
        public DateTime? TermStart { get; set; }

        /// <summary>Gets or sets the date the term of office expires.</summary>
        [Display(Name = "Term End")]
        [DataType(DataType.Date)]
        public DateTime? TermEnd { get; set; }

        /// <summary>Gets or sets the authority that appointed or recognised the member.</summary>
        [StringLength(256, ErrorMessage = "An appointing authority cannot be longer than 256 characters.")]
        [Display(Name = "Appointing / Recognising Authority")]
        public string AppointingAuthority { get; set; }

        /// <summary>Gets or sets the reference of the appointment instrument.</summary>
        [StringLength(128, ErrorMessage = "An appointment reference cannot be longer than 128 characters.")]
        [Display(Name = "Appointment Reference")]
        public string AppointmentReference { get; set; }

        /// <summary>Gets or sets notes about the membership.</summary>
        [StringLength(1000, ErrorMessage = "Notes cannot be longer than 1000 characters.")]
        [Display(Name = "Notes")]
        public string Notes { get; set; }

        /// <summary>Gets or sets the position the member holds.</summary>
        [Display(Name = "Position")]
        public eTraditionalCouncilMemberPosition Position { get; set; }

        /// <summary>Gets or sets how the member came to hold their seat.</summary>
        /// <remarks>Requirement 10.</remarks>
        [Display(Name = "Appointment Type")]
        public eCouncilAppointmentType AppointmentType { get; set; }

        /// <summary>Gets or sets the method through which the member was appointed or elected.</summary>
        /// <remarks>
        /// Requirement 11. Free text, because the routes a council uses are not a list anyone
        /// can close - "elected at the community meeting of 12 March 2024" is the answer, and no
        /// dropdown holds it.
        /// </remarks>
        [StringLength(256, ErrorMessage = "An appointment method cannot be longer than 256 characters.")]
        [Display(Name = "Appointment Method")]
        public string AppointmentMethod { get; set; }

        /// <summary>Gets or sets the member's own contact number.</summary>
        [StringLength(20, ErrorMessage = "A contact number cannot be longer than 20 characters.")]
        [Display(Name = "Contact Number")]
        public string ContactNumber { get; set; }

        /// <summary>Gets or sets the member's own email address.</summary>
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [StringLength(128, ErrorMessage = "An email address cannot be longer than 128 characters.")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        /// <summary>Gets or sets the street line of the member's residential address.</summary>
        [StringLength(256, ErrorMessage = "A street address cannot be longer than 256 characters.")]
        [Display(Name = "Street Address")]
        public string StreetLine { get; set; }

        /// <summary>Gets or sets the town or city of the member's residential address.</summary>
        [StringLength(100, ErrorMessage = "A town or city cannot be longer than 100 characters.")]
        [Display(Name = "Town / City")]
        public string City { get; set; }

        /// <summary>Gets or sets the province of the member's residential address.</summary>
        [Display(Name = "Province")]
        public eProvince? Province { get; set; }

        /// <summary>Gets or sets the postal code of the member's residential address.</summary>
        [Range(0, 9999, ErrorMessage = "Enter a valid postal code.")]
        [Display(Name = "Postal Code")]
        public int? PostalCode { get; set; }

        #region Read-only

        /// <summary>
        /// Gets or sets the member's resolved display name.
        /// </summary>
        /// <remarks>
        /// Filled by the service on read, and never taken from a post - it is derived from
        /// the community member or from this membership's own particulars.
        /// </remarks>
        [BindNever]
        [Display(Name = "Member")]
        public string Name { get; set; }

        /// <summary>Gets or sets the council's reference for this membership.</summary>
        /// <remarks>Generated on registration; never posted.</remarks>
        [BindNever]
        [Display(Name = "Membership Reference")]
        public string MembershipReference { get; set; }

        /// <summary>Gets or sets the member's standing on the council.</summary>
        /// <remarks>
        /// Changed only through <c>SetMembershipStatusAsync</c>, which requires a reason and
        /// records the change. Accepting it from a post would let a form end a membership
        /// with no reason and no history.
        /// </remarks>
        [BindNever]
        [Display(Name = "Status")]
        public eAppointmentStatus MembershipStatus { get; set; }

        /// <summary>Gets or sets the council's name, for display.</summary>
        [BindNever]
        [Display(Name = "Traditional Council")]
        public string TraditionalCouncilName { get; set; }

        /// <summary>
        /// Gets or sets whether the membership is held by a registered community member.
        /// </summary>
        [BindNever]
        public bool IsRegisteredResident { get; set; }

        /// <summary>Gets or sets the village the member is associated with on the council.</summary>
        /// <remarks>Requirement 7. Not where they live; see the entity.</remarks>
        [Display(Name = "Village")]
        public Guid? VillageId { get; set; }

        /// <summary>Gets or sets the section or traditional ward within that village.</summary>
        [Display(Name = "Section / Traditional Ward")]
        public Guid? VillageSectionId { get; set; }

        /// <summary>Gets or sets the municipal ward the member is associated with.</summary>
        [Display(Name = "Municipal Ward")]
        public Guid? WardId { get; set; }

        /// <summary>Gets or sets the Traditional Council Office the member is based at.</summary>
        /// <remarks>Requirement 25.</remarks>
        [Display(Name = "Council Office")]
        public Guid? TraditionalCouncilOfficeId { get; set; }

        /// <summary>Gets or sets the senior traditional leader who holds this membership.</summary>
        /// <remarks>Requirement 28.</remarks>
        [Display(Name = "Senior Traditional Leader")]
        public Guid? ChiefId { get; set; }

        /// <summary>Gets or sets the headman who holds this membership.</summary>
        /// <remarks>Requirement 28.</remarks>
        [Display(Name = "Headman")]
        public Guid? HeadsmanId { get; set; }

        /// <summary>Gets or sets the associated village's name, for display.</summary>
        [BindNever]
        public string VillageName { get; set; }

        /// <summary>Gets or sets the associated section's name, for display.</summary>
        [BindNever]
        public string VillageSectionName { get; set; }

        /// <summary>Gets or sets the associated ward, for display.</summary>
        [BindNever]
        public string WardName { get; set; }

        /// <summary>Gets or sets the office's name, for display.</summary>
        [BindNever]
        public string OfficeName { get; set; }

        /// <summary>
        /// Gets or sets the village the member actually <b>lives</b> in, where they are a
        /// registered resident.
        /// </summary>
        /// <remarks>
        /// Shown beside <see cref="VillageName"/> rather than merged with it. The council
        /// association and the residence are different facts, and a screen that showed only
        /// one of them would imply they are the same.
        /// </remarks>
        [BindNever]
        public string ResidentialVillageName { get; set; }

        /// <summary>
        /// Gets or sets how this member holds their seat as a traditional leader, where they
        /// do - "Senior Traditional Leader" or "Headman".
        /// </summary>
        /// <remarks>Requirement 28. Null for a member who is not a traditional leader.</remarks>
        [BindNever]
        public string LeaderRole { get; set; }

        /// <summary>
        /// Gets or sets the identification number on display, from whichever source holds it.
        /// </summary>
        [BindNever]
        [Display(Name = "Identification Number")]
        public string DisplayIdNumber { get; set; }

        /// <summary>
        /// Gets or sets whether the term of office has run out.
        /// </summary>
        /// <remarks>
        /// Requirement 51. Derived on read from <see cref="TermEnd"/>, because a term with an
        /// end date in the past has expired whether or not anyone recorded it.
        /// </remarks>
        [BindNever]
        public bool HasExpiredTerm { get; set; }

        /// <summary>Gets or sets whether this is a current membership.</summary>
        [BindNever]
        public bool IsActive { get; set; }

        /// <summary>Gets or sets who last changed the membership.</summary>
        [BindNever]
        public string ModifiedBy { get; set; }

        /// <summary>Gets or sets when the membership was last changed.</summary>
        [BindNever]
        public DateTime ModifiedOn { get; set; }

        #endregion
    }
}
