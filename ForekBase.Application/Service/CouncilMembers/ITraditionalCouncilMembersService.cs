// <copyright file="ITraditionalCouncilMembers.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    15/04/2025 16:06 PM
// Purpose:         Defines the ITraditionalCouncilMembers service

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.CouncilMembers
{
    /// <summary>
    /// Provides traditional council membership operations.
    /// </summary>
    /// <remarks>
    /// Four of the five methods this interface originally declared were implemented as
    /// <c>throw new NotImplementedException()</c>, so a registered member could not be read,
    /// listed, corrected or removed. The read and update paths are real now, and the methods
    /// that change a membership's standing, position or term are separate from the ones that
    /// correct its details - each of those records history, and a single Update that did
    /// everything could not say which of them happened or why.
    /// </remarks>
    public interface ITraditionalCouncilMembersService
    {
        /// <summary>
        /// Retrieves one council membership.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The membership, or null when there is no such record.</returns>
        Task<TraditionalCouncilMemberViewModel> GetTraditionalCouncilMemberAsync(
            Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves every current council membership.
        /// </summary>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The current memberships.</returns>
        Task<IEnumerable<TraditionalCouncilMemberViewModel>> GetAllTraditionalCouncilMembersAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves council memberships, optionally narrowed to one council, searched and
        /// filtered.
        /// </summary>
        /// <param name="traditionalCouncilId">The council to narrow to, or null for all.</param>
        /// <param name="search">Matched against name, identification number and membership reference.</param>
        /// <param name="position">The position to filter to, or null for all.</param>
        /// <param name="status">The standing to filter to, or null for all.</param>
        /// <param name="includeFormer">Whether memberships that have ended are included.</param>
        /// <param name="appointmentType">The appointment route to filter to, or null for all.</param>
        /// <param name="villageId">The associated village to filter to, or null for all.</param>
        /// <param name="termFilter">Which members to show by the state of their term.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The matching memberships, current ones first.</returns>
        /// <remarks>
        /// Requirements 62, 63 and 64. The search covers the name, the membership reference
        /// and every identification number a membership can be reached by - its own, the
        /// linked resident's, and the linked traditional leader's - because requirement 62
        /// asks to find a member by their ID number and does not care which record holds it.
        /// </remarks>
        Task<IEnumerable<TraditionalCouncilMemberViewModel>> GetMembersAsync(
            Guid? traditionalCouncilId = null,
            string search = null,
            eTraditionalCouncilMemberPosition? position = null,
            eAppointmentStatus? status = null,
            bool includeFormer = false,
            eCouncilAppointmentType? appointmentType = null,
            Guid? villageId = null,
            eCouncilTermFilter termFilter = eCouncilTermFilter.Any,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Registers a council membership.
        /// </summary>
        /// <param name="createTraditionalCouncilMemberViewModel">The membership details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        Task<ValidationResponse> CreateTraditionalCouncilMemberAsync(
            TraditionalCouncilMemberViewModel createTraditionalCouncilMemberViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Corrects a council membership's details.
        /// </summary>
        /// <param name="traditionalCouncilMemberViewModel">The corrected details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Requirement 35. Deliberately does not move a member between positions, change
        /// their standing or extend their term: those are
        /// <see cref="ChangePositionAsync"/>, <see cref="SetMembershipStatusAsync"/> and
        /// <see cref="RenewTermAsync"/>, each of which records what happened.
        /// </remarks>
        Task<ValidationResponse> UpdateTraditionalCouncilMemberAsync(
            TraditionalCouncilMemberViewModel traditionalCouncilMemberViewModel,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Refuses to delete a membership record.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A failed <see cref="ValidationResponse"/> explaining what to do instead.</returns>
        /// <remarks>
        /// Requirements 71 and 72 forbid losing a historical membership record, so there is
        /// no delete. A membership ends by recording why it ended, through
        /// <see cref="SetMembershipStatusAsync"/>, and the record stays.
        /// </remarks>
        Task<ValidationResponse> DeleteTraditionalCouncilMemberAsync(
            Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Changes a member's standing on the council.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="status">The new standing.</param>
        /// <param name="reason">Why the standing changed. Required when the membership ends.</param>
        /// <param name="effectiveOn">The date it took effect. Defaults to today.</param>
        /// <param name="authority">The authority the decision was taken on.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>Requirements 43 to 49.</remarks>
        Task<ValidationResponse> SetMembershipStatusAsync(
            Guid id,
            eAppointmentStatus status,
            string reason,
            DateTime? effectiveOn = null,
            string authority = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Moves a member from one council position to another.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="position">The position the member moves to.</param>
        /// <param name="reason">Why the member moved.</param>
        /// <param name="effectiveOn">The date it took effect. Defaults to today.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Requirement 36: the move is recorded, so the previous appointment is not lost.
        /// Requirement 20 applies - the member cannot move into a single-occupant position
        /// somebody else is serving in.
        /// </remarks>
        Task<ValidationResponse> ChangePositionAsync(
            Guid id,
            eTraditionalCouncilMemberPosition position,
            string reason,
            DateTime? effectiveOn = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Renews or extends a member's term of office.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="newTermEnd">The date the renewed term expires, or null for open-ended.</param>
        /// <param name="reason">Why the term was renewed.</param>
        /// <param name="newTermStart">The date the renewed term commences. Defaults to unchanged.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Requirements 37 and 38. Reappointment of a member whose term expired runs through
        /// here as well: the renewal restores them to active and the history says so.
        /// </remarks>
        Task<ValidationResponse> RenewTermAsync(
            Guid id,
            DateTime? newTermEnd,
            string reason,
            DateTime? newTermStart = null,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves a membership's appointment and position history, most recent first.
        /// </summary>
        /// <param name="id">The membership's identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The history entries.</returns>
        /// <remarks>Requirement 65.</remarks>
        Task<IEnumerable<CouncilMembershipChangeViewModel>> GetMembershipHistoryAsync(
            Guid id, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the single-occupant positions on a council that nobody holds.
        /// </summary>
        /// <param name="traditionalCouncilId">The council to look at.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The vacant positions.</returns>
        /// <remarks>Requirements 41 and 42.</remarks>
        Task<IEnumerable<VacantCouncilPositionViewModel>> GetVacantPositionsAsync(
            Guid traditionalCouncilId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves serving members whose term of office has run out.
        /// </summary>
        /// <param name="traditionalCouncilId">The council to narrow to, or null for all.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The members whose terms have expired, longest expired first.</returns>
        /// <remarks>Requirement 51.</remarks>
        Task<IEnumerable<TraditionalCouncilMemberViewModel>> GetExpiredTermsAsync(
            Guid? traditionalCouncilId = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the composition of one council's membership.
        /// </summary>
        /// <param name="traditionalCouncilId">The council to look at.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The composition, or null when there is no such council.</returns>
        /// <remarks>The part of requirement 66 this module can answer on its own.</remarks>
        Task<CouncilCompositionViewModel> GetCompositionAsync(
            Guid traditionalCouncilId, CancellationToken cancellationToken = default);

        /// <summary>
        /// Retrieves the villages, sections, wards, offices and traditional leaders a
        /// membership of one council may be associated with.
        /// </summary>
        /// <param name="traditionalCouncilId">The council to look at.</param>
        /// <param name="excluding">
        /// A membership whose own leader is to be offered even though it is taken, so that
        /// editing a membership does not drop the leader already on it.
        /// </param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The choices, empty when there is no such council.</returns>
        /// <remarks>
        /// Requirements 7, 25 and 28. These come from here, and not from the village, ward,
        /// office and leadership services, so that the pickers can only offer what the save
        /// will accept.
        /// </remarks>
        Task<CouncilMemberPlaceChoicesViewModel> GetPlaceChoicesAsync(
            Guid traditionalCouncilId,
            Guid? excluding = null,
            CancellationToken cancellationToken = default);
    }
}
