// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/Dec/2026 13:40 PM
// Purpose:         Defines the choices a council membership's place and leader pickers offer

#region Usings
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Carries the villages, sections, wards, offices and traditional leaders a given council
    /// may associate a membership with.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Requirements 7, 25 and 28. These lists come from the membership service rather than
    /// from the village, ward, office and leadership services separately, and that is
    /// deliberate: the service refuses a village belonging to another council, a section
    /// belonging to another village, a ward the council does not cover, an office of another
    /// council and a leader outside the council's own leadership. If the pickers were filled
    /// from somewhere else they could offer a choice the save then refuses, which reads to the
    /// user as the system being broken. One query answers both questions.
    /// </para>
    /// <para>
    /// Everything here is scoped to one council, so the lists are small enough to send whole
    /// and filter in the browser rather than fetching each level on change.
    /// </para>
    /// </remarks>
    public record CouncilMemberPlaceChoicesViewModel
    {
        /// <summary>Gets or sets the council these choices belong to.</summary>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>Gets or sets the villages under the council.</summary>
        public IReadOnlyList<SelectViewModel> Villages { get; set; } = new List<SelectViewModel>();

        /// <summary>Gets or sets the sections of those villages.</summary>
        public IReadOnlyList<CouncilMemberSectionChoiceViewModel> Sections { get; set; }
            = new List<CouncilMemberSectionChoiceViewModel>();

        /// <summary>Gets or sets the municipal wards the council covers.</summary>
        public IReadOnlyList<SelectViewModel> Wards { get; set; } = new List<SelectViewModel>();

        /// <summary>Gets or sets the council's offices.</summary>
        public IReadOnlyList<SelectViewModel> Offices { get; set; } = new List<SelectViewModel>();

        /// <summary>
        /// Gets or sets the traditional leaders who may hold a membership of this council.
        /// </summary>
        /// <remarks>
        /// Requirement 28: the council's own senior traditional leader and the headmen under
        /// him. A leader already holding a current membership is left out, because offering
        /// them would only produce a refusal.
        /// </remarks>
        public IReadOnlyList<CouncilMemberLeaderChoiceViewModel> Leaders { get; set; }
            = new List<CouncilMemberLeaderChoiceViewModel>();

        /// <summary>
        /// Gets or sets the registered residents who may be appointed to this council.
        /// </summary>
        /// <remarks>
        /// <para>
        /// The residents of the council's own villages, and nobody else's. The register screen
        /// used to offer every resident in the tenant, which was wrong in two ways at once: it
        /// showed a confined clerk the names of people living under another council, and it let
        /// anybody appoint one of them to a council they have nothing to do with — the save path
        /// accepted it, because nothing checked.
        /// </para>
        /// <para>
        /// A resident's council is not recorded on the resident. It follows their village, so it
        /// is reached the same way the sections are: the council's villages first, then the
        /// people in them. That indirection is exactly why <c>CommunityMember</c> is not in the
        /// council query filter's allow-list and why this had to be answered here, by the query
        /// that already knows which council it is building choices for.
        /// </para>
        /// </remarks>
        public IReadOnlyList<SelectViewModel> Residents { get; set; } = new List<SelectViewModel>();
    }

    /// <summary>A village section offered by the section picker.</summary>
    public record CouncilMemberSectionChoiceViewModel
    {
        /// <summary>Gets or sets the section's identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the section's name.</summary>
        public string DisplayText { get; set; }

        /// <summary>Gets or sets the village the section sits in.</summary>
        /// <remarks>
        /// Sent with every section so the browser can narrow the section list to the chosen
        /// village without another request, and so a section can never be offered under a
        /// village it does not belong to.
        /// </remarks>
        public Guid VillageId { get; set; }
    }

    /// <summary>A traditional leader offered by the leader picker.</summary>
    public record CouncilMemberLeaderChoiceViewModel
    {
        /// <summary>Gets or sets the leader's identifier.</summary>
        public Guid Id { get; set; }

        /// <summary>Gets or sets the leader's name, for display.</summary>
        public string DisplayText { get; set; }

        /// <summary>
        /// Gets or sets whether this is the senior traditional leader, as opposed to a headman.
        /// </summary>
        /// <remarks>
        /// The two are stored in different columns, so the form has to know which one it is
        /// posting. A single picker with this flag keeps that decision out of the user's
        /// hands - they choose a person, not a column.
        /// </remarks>
        public bool IsSeniorTraditionalLeader { get; set; }
    }
}
