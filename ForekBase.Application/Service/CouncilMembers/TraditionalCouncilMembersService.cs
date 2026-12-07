// <copyright file="TraditionalCouncilMembersService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    25/04/2025 16:29 PM
// Purpose:         Defines the Traditional Council Members Service

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Application.Service.Permissions;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Permissions;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.CouncilMembers
{
    /// <summary>
    /// Provides traditional council membership operations.
    /// </summary>
    /// <remarks>
    /// <para>
    /// What this service was: one working method and four that threw. The one that worked
    /// guarded against duplicates with
    /// <c>DoesEntityExistAsync&lt;TraditionalCouncil&gt;(tc =&gt; tc.Name == model.Name)</c> -
    /// the wrong entity entirely, so it asked whether a <i>council</i> existed whose name
    /// matched the <i>member's</i> name. A member who shared a council's name was refused
    /// with a message about duplicate members, and two identical members both registered. It
    /// also hardcoded "System" as the actor, assigned a whole <c>CommunityMember</c> from the
    /// posted view model, validated nothing, and rethrew exceptions as
    /// <c>new Exception(ex.Message)</c>, losing the stack trace.
    /// </para>
    /// <para>
    /// The model now distinguishes a membership from the person holding it: a registered
    /// resident is pointed at rather than copied, and the membership carries its own
    /// particulars only for someone who is not on the residents' register.
    /// </para>
    /// </remarks>
    public class TraditionalCouncilMembersService : ITraditionalCouncilMembersService
    {
        #region Fields

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";

        /// <summary>Prefix of a generated membership reference.</summary>
        private const string ReferencePrefix = "TCM";

        /// <summary>The age bands requirement 66's demographics are reported in.</summary>
        /// <remarks>
        /// Bounded at 18 below because a council member cannot be a child, and open above.
        /// The 18-35 band is South Africa's statutory definition of a youth, which is the one
        /// band here that anybody is likely to be asked about by name; the rest are decades,
        /// chosen because they are the least surprising thing to choose and not because any
        /// rule names them.
        /// </remarks>
        private static readonly (string Label, int From, int To)[] AgeBands =
        {
            ("18-35 (youth)", 18, 35),
            ("36-45", 36, 45),
            ("46-55", 46, 55),
            ("56-65", 56, 65),
            ("66 and over", 66, int.MaxValue),
        };

        /// <summary>Navigations a membership needs to be displayed.</summary>
        /// <remarks>
        /// <c>CommunityMember.Village</c> is where the member actually lives, which the
        /// profile shows beside the village they answer for on the council (requirement 7) -
        /// two different facts, and a screen showing one of them would imply they are the
        /// same. <c>Ward.Municipality</c> is loaded because a ward is a number inside a
        /// municipality and has no name without it.
        /// </remarks>
        private const string MemberIncludes =
            "TraditionalCouncil,CommunityMember,CommunityMember.Village,"
            + "CommunityMember.ContactDetails,CommunityMember.Address,ContactDetails,Address,"
            + "Village,VillageSection,Ward,Ward.Municipality,TraditionalCouncilOffice,Chief,Headsman";

        /// <summary>
        /// The standings a council membership may hold.
        /// </summary>
        /// <remarks>
        /// Requirement 49 names exactly these seven. <see cref="eAppointmentStatus"/> is
        /// shared with traditional leaders and councillors and carries several more -
        /// Pending Recognition, Acting, Disputed, Awaiting Approval - which mean nothing for a
        /// council membership, so the service refuses them rather than storing a standing no
        /// screen can explain. Acting appointments (requirements 39 and 40) are a separate
        /// arrangement with its own dates, not a status.
        /// </remarks>
        private static readonly eAppointmentStatus[] MembershipStatuses =
        {
            eAppointmentStatus.Active,
            eAppointmentStatus.Suspended,
            eAppointmentStatus.Resigned,
            eAppointmentStatus.Retired,
            eAppointmentStatus.TermExpired,
            eAppointmentStatus.Dismissed,
            eAppointmentStatus.Deceased,
        };

        private readonly IUnitOfWork _context;
        private readonly ILogger<TraditionalCouncilMembersService> _logger;
        private readonly ICurrentUserContext _currentUser;
        private readonly ICouncilContext _councilContext;
        private readonly IPermissionCache _permissionCache;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="TraditionalCouncilMembersService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="currentUser">Supplies the acting user for the audit columns.</param>
        /// <param name="councilContext">
        /// The council a confined user is held to. Optional: when it is absent the service
        /// behaves as it did before Phase H, which keeps every existing caller working.
        /// </param>
        /// <param name="permissionCache">
        /// The permission cache. Phase G: a membership ending or being suspended withdraws the
        /// permissions it carried (requirement 52), and a withdrawal that takes up to a minute
        /// to bite is not a withdrawal. Optional for the same reason the council context is.
        /// </param>
        public TraditionalCouncilMembersService(
            IUnitOfWork context,
            ILogger<TraditionalCouncilMembersService> logger,
            ICurrentUserContext currentUser,
            ICouncilContext councilContext = null,
            IPermissionCache permissionCache = null)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
            _councilContext = councilContext;
            _permissionCache = permissionCache;
        }

        #region Registration

        /// <inheritdoc />
        public async Task<ValidationResponse> CreateTraditionalCouncilMemberAsync(
            TraditionalCouncilMemberViewModel model,
            CancellationToken cancellationToken = default)
        {
            if (model == null)
            {
                return new ValidationResponse("No council member details were supplied.");
            }

            var shape = ValidateShape(model);

            if (shape.IsError)
            {
                return shape;
            }

            // Phase H. Before the lookup below, which is council-filtered and would otherwise
            // report another council as "not found". The save would be refused regardless -
            // ApplicationDbContext.RefuseCouncilEscape is what guarantees that - but it throws,
            // and this says what happened in words a clerk can act on.
            var outsideScope = CouncilScope.Refuse(
                _councilContext, model.TraditionalCouncilId, "members");

            if (outsideScope != null)
            {
                return outsideScope;
            }

            try
            {
                var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                    c => c.Id == model.TraditionalCouncilId, cancellationToken: cancellationToken);

                if (council == null)
                {
                    return new ValidationResponse("The traditional council was not found.");
                }

                var identity = await ResolveIdentityAsync(model, cancellationToken);

                if (identity.Response.IsError)
                {
                    return identity.Response;
                }

                var duplicate = await FindActiveMembershipAsync(
                    model.TraditionalCouncilId,
                    model.CommunityMemberId,
                    model.ChiefId,
                    model.HeadsmanId,
                    identity.IdNumber,
                    null,
                    cancellationToken);

                if (duplicate != null)
                {
                    return new ValidationResponse(
                        $"{duplicate.Name} already holds a current membership of {council.Name}.");
                }

                var places = await ValidatePlacesAsync(
                    model, model.TraditionalCouncilId, cancellationToken);

                if (places.IsError)
                {
                    return places;
                }

                var occupied = await FindPositionHolderAsync(
                    model.TraditionalCouncilId, model.Position, null, cancellationToken);

                if (occupied != null)
                {
                    return new ValidationResponse(
                        $"{model.Position.GetDisplayName()} is already held by {occupied.Name}. " +
                        "Record their departure or move them to another position first.");
                }

                var reference = await ResolveReferenceAsync(cancellationToken);

                if (reference.Response != null)
                {
                    return reference.Response;
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                var member = new TraditionalCouncilMembers
                {
                    Id = Guid.NewGuid(),
                    TraditionalCouncilId = model.TraditionalCouncilId,
                    CommunityMemberId = model.CommunityMemberId,
                    ChiefId = Identifier(model.ChiefId),
                    HeadsmanId = Identifier(model.HeadsmanId),
                    VillageId = Identifier(model.VillageId),
                    VillageSectionId = Identifier(model.VillageSectionId),
                    WardId = Identifier(model.WardId),
                    TraditionalCouncilOfficeId = Identifier(model.TraditionalCouncilOfficeId),
                    MembershipReference = reference.Value,
                    Name = identity.DisplayName,
                    Position = model.Position,
                    MembershipStatus = eAppointmentStatus.Active,
                    AppointmentDate = model.AppointmentDate.Date,
                    TermStart = model.TermStart?.Date,
                    TermEnd = model.TermEnd?.Date,
                    AppointingAuthority = Trimmed(model.AppointingAuthority),
                    AppointmentReference = Trimmed(model.AppointmentReference),
                    AppointmentType = model.AppointmentType,
                    AppointmentMethod = Trimmed(model.AppointmentMethod),
                    Notes = Trimmed(model.Notes),
                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                    IsActive = true,
                    Version = "1.0.0",
                };

                // Own particulars only for a member this system knows nowhere else. Where
                // the membership names a registered resident, or a traditional leader
                // (requirement 28), these stay null on purpose: that record is the single
                // place their name, ID, contact details and address live, which is
                // requirement 3. Copying a chief's ID number onto his council membership
                // would be the same duplication by another route.
                if (member.CommunityMemberId == null && member.ChiefId == null && member.HeadsmanId == null)
                {
                    member.FullName = Trimmed(model.FullName);
                    member.LastName = Trimmed(model.LastName);
                    member.IDNumber = identity.IdNumber;
                    member.ContactDetails = BuildContactDetails(model, actor);
                    member.Address = BuildAddress(model, actor);
                }

                var created = await _context.CouncilMembers.CreateEntityAsync(
                    member, cancellationToken: cancellationToken);

                if (created == null)
                {
                    return new ValidationResponse("Something went wrong while recording the council membership.");
                }

                await AppendChangeAsync(
                    member.Id,
                    eCouncilMembershipChangeType.Appointment,
                    previous: null,
                    next: model.Position.GetDisplayName(),
                    reason: Trimmed(model.AppointmentReference) == null
                        ? null
                        : $"Appointment reference {Trimmed(model.AppointmentReference)}",
                    authority: Trimmed(model.AppointingAuthority),
                    effectiveOn: member.AppointmentDate,
                    label: $"Appointed as {model.Position.GetDisplayName()}",
                    actor: actor,
                    cancellationToken: cancellationToken);

                await MirrorSubstantiveAsync(member, actor, cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Council membership {Reference} recorded for {Name} as {Position} on {Council} by {Actor}.",
                    member.MembershipReference, member.Name, member.Position, council.Name, actor);

                model.Id = member.Id;
                model.MembershipReference = member.MembershipReference;
                model.Name = member.Name;

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to record a council membership on council {CouncilId}.", model.TraditionalCouncilId);
                return new ValidationResponse("An unexpected error occurred while recording the council membership.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> UpdateTraditionalCouncilMemberAsync(
            TraditionalCouncilMemberViewModel model,
            CancellationToken cancellationToken = default)
        {
            if (model == null)
            {
                return new ValidationResponse("No council member details were supplied.");
            }

            if (model.Id == Guid.Empty)
            {
                return new ValidationResponse("A council member must be identified.");
            }

            try
            {
                var member = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                    m => m.Id == model.Id,
                    includes: MemberIncludes,
                    asNoTracking: false,
                    cancellationToken: cancellationToken);

                if (member == null)
                {
                    return new ValidationResponse("Council member not found.");
                }

                // The council a membership belongs to is not a correction. Moving a member to
                // another council is a new appointment there and a departure from this one,
                // and quietly reassigning the row would take the appointment history with it.
                // Who holds the seat is pinned for the same reason, and that now means the
                // traditional leader link as well as the resident one (requirement 28):
                // swapping one chief for another on a standing membership is not a typo being
                // put right, it is a different person serving on the council.
                model = model with
                {
                    TraditionalCouncilId = member.TraditionalCouncilId,
                    CommunityMemberId = member.CommunityMemberId,
                    ChiefId = member.ChiefId,
                    HeadsmanId = member.HeadsmanId,
                    Position = member.Position,
                };

                var shape = ValidateShape(model, requirePosition: false);

                if (shape.IsError)
                {
                    return shape;
                }

                var identity = await ResolveIdentityAsync(model, cancellationToken);

                if (identity.Response.IsError)
                {
                    return identity.Response;
                }

                if (member.CommunityMemberId == null && identity.IdNumber != member.IDNumber)
                {
                    var clash = await FindActiveMembershipAsync(
                        member.TraditionalCouncilId,
                        null,
                        null,
                        null,
                        identity.IdNumber,
                        member.Id,
                        cancellationToken);

                    if (clash != null)
                    {
                        return new ValidationResponse(
                            $"{clash.Name} already holds a current membership with identification number '{identity.IdNumber}'.");
                    }
                }

                var places = await ValidatePlacesAsync(
                    model, member.TraditionalCouncilId, cancellationToken);

                if (places.IsError)
                {
                    return places;
                }

                var actor = GetActor();

                member.Name = identity.DisplayName;
                member.AppointmentDate = model.AppointmentDate.Date;
                member.AppointingAuthority = Trimmed(model.AppointingAuthority);
                member.AppointmentReference = Trimmed(model.AppointmentReference);

                // Requirements 10 and 11. Correctable particulars, unlike the position and the
                // standing, which have their own methods because each of those writes history.
                member.AppointmentType = model.AppointmentType;
                member.AppointmentMethod = Trimmed(model.AppointmentMethod);
                member.Notes = Trimmed(model.Notes);

                // Requirements 7 and 25. Where on the ground the member answers for, and
                // which office they work from, are facts about the appointment that a council
                // revises - a village renamed, a member moved to the satellite office - so
                // unlike the identity and the seat they are correctable here.
                member.VillageId = Identifier(model.VillageId);
                member.VillageSectionId = Identifier(model.VillageSectionId);
                member.WardId = Identifier(model.WardId);
                member.TraditionalCouncilOfficeId = Identifier(model.TraditionalCouncilOfficeId);

                member.ModifiedBy = actor;
                member.ModifiedOn = DateTime.UtcNow;

                if (member.CommunityMemberId == null && member.ChiefId == null && member.HeadsmanId == null)
                {
                    member.FullName = Trimmed(model.FullName);
                    member.LastName = Trimmed(model.LastName);
                    member.IDNumber = identity.IdNumber;

                    await ApplyContactDetailsAsync(member, model, actor, cancellationToken);
                    await ApplyAddressAsync(member, model, actor, cancellationToken);
                }

                await _context.CouncilMembers.Update(member);
                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Council membership {Reference} corrected by {Actor}.", member.MembershipReference, actor);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to correct council membership {MemberId}.", model.Id);
                return new ValidationResponse("An unexpected error occurred while correcting the council membership.");
            }
        }

        /// <inheritdoc />
        public Task<ValidationResponse> DeleteTraditionalCouncilMemberAsync(
            Guid id, CancellationToken cancellationToken = default)
        {
            // Requirements 71 and 72. There is no delete, and this does not pretend to be
            // one: a membership record is the council's account of who served and when, and
            // removing it is exactly what the specification forbids. It is also what the
            // generic repository would quietly do, because its soft delete is commented out.
            _logger.LogInformation(
                "Refused a request to delete council membership {MemberId}: membership records are retained.", id);

            return Task.FromResult(new ValidationResponse(
                "Council membership records are retained and cannot be deleted. " +
                "Record how the membership ended instead - a resignation, retirement, removal or death."));
        }

        #endregion

        #region Standing, position and term

        /// <inheritdoc />
        public async Task<ValidationResponse> SetMembershipStatusAsync(
            Guid id,
            eAppointmentStatus status,
            string reason,
            DateTime? effectiveOn = null,
            string authority = null,
            CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("A council member must be identified.");
            }

            if (!MembershipStatuses.Contains(status))
            {
                return new ValidationResponse(
                    $"'{status.GetDisplayName()}' is not a council membership status.");
            }

            if (status != eAppointmentStatus.Active && string.IsNullOrWhiteSpace(reason))
            {
                return new ValidationResponse(
                    $"A reason is required to record a council member as {status.GetDisplayName().ToLowerInvariant()}.");
            }

            try
            {
                var member = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                    m => m.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (member == null)
                {
                    return new ValidationResponse("Council member not found.");
                }

                if (member.MembershipStatus == status)
                {
                    return new ValidationResponse(
                        $"{member.Name} is already recorded as {status.GetDisplayName().ToLowerInvariant()}.");
                }

                // Requirement 48 is reinstatement of a *suspended* member, which is the only
                // way back to active. A member who resigned, retired, was removed or died has
                // no membership to reinstate - someone returning to the council is a new
                // appointment - and an expired term is renewed, not re-flagged.
                if (status == eAppointmentStatus.Active && EndsMembership(member.MembershipStatus))
                {
                    return new ValidationResponse(
                        member.MembershipStatus == eAppointmentStatus.TermExpired
                            ? $"{member.Name}'s term has expired. Renew or extend the term instead of changing the status."
                            : $"{member.Name}'s membership ended ({member.MembershipStatus.GetDisplayName().ToLowerInvariant()}). "
                              + "Record a new appointment rather than reinstating this one.");
                }

                var actor = GetActor();
                var effective = (effectiveOn ?? DateTime.UtcNow).Date;
                var previous = member.MembershipStatus;

                member.MembershipStatus = status;
                member.ModifiedBy = actor;
                member.ModifiedOn = DateTime.UtcNow;

                // IsActive follows the standing. Keeping the two in step is what frees the
                // person's identification number and their position for a later membership:
                // both uniqueness indexes are filtered on the status. A suspension is
                // deliberately not an ending - a suspended member keeps their seat, which is
                // why requirement 48 can reinstate them into it.
                member.IsActive = !EndsMembership(status);

                await _context.CouncilMembers.Update(member);

                await AppendChangeAsync(
                    member.Id,
                    eCouncilMembershipChangeType.Status,
                    previous.GetDisplayName(),
                    status.GetDisplayName(),
                    Trimmed(reason),
                    Trimmed(authority),
                    effective,
                    $"{previous.GetDisplayName()} to {status.GetDisplayName()}",
                    actor,
                    cancellationToken);

                // A membership that has ended holds no positions. Leaving them open would
                // keep a departed member on the composition and, worse, hold a single-occupant
                // position against whoever actually serves in it now.
                if (!member.IsActive)
                {
                    await ReleasePositionsAsync(
                        member.Id,
                        effective,
                        $"Membership ended ({status.GetDisplayName().ToLowerInvariant()}).",
                        actor,
                        cancellationToken);

                    // And no committee seats either. Phase F: somebody who has resigned from
                    // the council cannot still be sitting on its finance committee, and a seat
                    // left open holds the chair of that committee against whoever actually
                    // holds it now - the same harm the positions above are released for.
                    await ReleaseCommitteeSeatsAsync(
                        member.Id,
                        effective,
                        $"Membership ended ({status.GetDisplayName().ToLowerInvariant()}).",
                        actor,
                        cancellationToken);
                }

                // Requirement 52. The permissions the seat earned go when the seat goes - and
                // when it is suspended, which is the case the requirement names separately and
                // which is not an ending: a suspended member keeps their seat and gets it back
                // on reinstatement, but is not to be acting for the council in the meantime.
                var withdrawing = !member.IsActive || status == eAppointmentStatus.Suspended;

                // The only route back to active is from suspension - every other ending is
                // refused above - so this is reinstatement, and reinstatement gives back what
                // the suspension took and nothing else.
                var restoring = status == eAppointmentStatus.Active;

                var grantsTouched = 0;

                if (withdrawing)
                {
                    grantsTouched = await WithdrawMembershipGrantsAsync(
                        member.Id, actor, cancellationToken);
                }
                else if (restoring)
                {
                    grantsTouched = await RestoreMembershipGrantsAsync(
                        member.Id, actor, cancellationToken);
                }

                await _context.SaveChangesAsync(cancellationToken);

                // After the save, and only if something changed. The cache keys a user's
                // grants on a generation counter behind a sixty-second expiry, so without this
                // a member removed from the council would keep acting for it for up to a
                // minute - which is the whole of what requirement 52 is trying to prevent.
                if (grantsTouched > 0)
                {
                    _permissionCache?.Invalidate();

                    _logger.LogInformation(
                        "{Count} role grant(s) of council member {MemberId} {Action} with the membership.",
                        grantsTouched,
                        member.Id,
                        withdrawing ? "withdrawn" : "restored");
                }

                _logger.LogInformation(
                    "Council member {Name} moved from {Previous} to {Status} by {Actor}. Reason: {Reason}",
                    member.Name, previous, status, actor, Trimmed(reason) ?? "(none given)");

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to change the status of council member {MemberId}.", id);
                return new ValidationResponse("An unexpected error occurred while changing the member's status.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> ChangePositionAsync(
            Guid id,
            eTraditionalCouncilMemberPosition position,
            string reason,
            DateTime? effectiveOn = null,
            CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("A council member must be identified.");
            }

            if (!Enum.IsDefined(typeof(eTraditionalCouncilMemberPosition), position))
            {
                return new ValidationResponse("A valid council position must be selected.");
            }

            try
            {
                var member = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                    m => m.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (member == null)
                {
                    return new ValidationResponse("Council member not found.");
                }

                if (member.Position == position)
                {
                    return new ValidationResponse(
                        $"{member.Name} already holds the position of {position.GetDisplayName()}.");
                }

                if (EndsMembership(member.MembershipStatus))
                {
                    return new ValidationResponse(
                        $"{member.Name}'s membership has ended, so they cannot be moved to another position.");
                }

                var occupied = await FindPositionHolderAsync(
                    member.TraditionalCouncilId, position, member.Id, cancellationToken);

                if (occupied != null)
                {
                    return new ValidationResponse(
                        $"{position.GetDisplayName()} is already held by {occupied.Name}. " +
                        "Record their departure or move them to another position first.");
                }

                var actor = GetActor();
                var previous = member.Position;

                member.Position = position;
                member.ModifiedBy = actor;
                member.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilMembers.Update(member);

                // Requirement 36. The appointment history is a separate record precisely so
                // that moving position does not overwrite where the member came from.
                await AppendChangeAsync(
                    member.Id,
                    eCouncilMembershipChangeType.Position,
                    previous.GetDisplayName(),
                    position.GetDisplayName(),
                    Trimmed(reason),
                    authority: null,
                    effectiveOn: (effectiveOn ?? DateTime.UtcNow).Date,
                    label: $"{previous.GetDisplayName()} to {position.GetDisplayName()}",
                    actor: actor,
                    cancellationToken: cancellationToken);

                // The column and its mirror move together or the two disagree, and a
                // disagreement would let the same position be one member's substantive seat
                // and another's additional one with neither index able to see the clash.
                await MirrorSubstantiveAsync(
                    member, actor, cancellationToken, effectiveOn: (effectiveOn ?? DateTime.UtcNow).Date);

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Council member {Name} moved from {Previous} to {Position} by {Actor}.",
                    member.Name, previous, position, actor);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to change the position of council member {MemberId}.", id);
                return new ValidationResponse("An unexpected error occurred while changing the member's position.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> RenewTermAsync(
            Guid id,
            DateTime? newTermEnd,
            string reason,
            DateTime? newTermStart = null,
            CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("A council member must be identified.");
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                return new ValidationResponse("A reason is required to renew or extend a term of office.");
            }

            try
            {
                var member = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                    m => m.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (member == null)
                {
                    return new ValidationResponse("Council member not found.");
                }

                if (EndsMembership(member.MembershipStatus)
                    && member.MembershipStatus != eAppointmentStatus.TermExpired)
                {
                    return new ValidationResponse(
                        $"{member.Name}'s membership ended ({member.MembershipStatus.GetDisplayName().ToLowerInvariant()}), "
                        + "so there is no term to renew. Record a new appointment instead.");
                }

                var start = (newTermStart ?? member.TermStart)?.Date;
                var end = newTermEnd?.Date;

                if (end != null && start != null && end <= start)
                {
                    return new ValidationResponse("A term of office must end after it commences.");
                }

                if (end != null && end < DateTime.UtcNow.Date)
                {
                    return new ValidationResponse(
                        "A renewed term cannot expire in the past. Record the membership as term expired instead.");
                }

                if (end == member.TermEnd && start == member.TermStart)
                {
                    return new ValidationResponse("The term of office is already recorded as that.");
                }

                // A member whose term had run out lost their seat, so somebody else may be
                // serving in it by now. Restoring them without checking would put two people
                // in a position only one may hold.
                if (member.MembershipStatus == eAppointmentStatus.TermExpired)
                {
                    var occupied = await FindPositionHolderAsync(
                        member.TraditionalCouncilId, member.Position, member.Id, cancellationToken);

                    if (occupied != null)
                    {
                        return new ValidationResponse(
                            $"{member.Position.GetDisplayName()} has since been filled by {occupied.Name}, "
                            + $"so {member.Name}'s term cannot be renewed into it.");
                    }
                }

                var actor = GetActor();
                var previousEnd = member.TermEnd;
                var wasExpired = member.MembershipStatus == eAppointmentStatus.TermExpired;

                member.TermStart = start;
                member.TermEnd = end;
                member.ModifiedBy = actor;
                member.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilMembers.Update(member);

                await AppendChangeAsync(
                    member.Id,
                    eCouncilMembershipChangeType.Term,
                    Describe(previousEnd),
                    Describe(end),
                    Trimmed(reason),
                    authority: null,
                    effectiveOn: (start ?? DateTime.UtcNow).Date,
                    label: $"Term to {Describe(end)}",
                    actor: actor,
                    cancellationToken: cancellationToken);

                // Requirement 38: a re-elected member whose term had expired is serving again,
                // and the status has to say so or every screen still calls them a former
                // member. Recorded as its own entry, because it is its own fact.
                if (wasExpired)
                {
                    member.MembershipStatus = eAppointmentStatus.Active;
                    member.IsActive = true;

                    await AppendChangeAsync(
                        member.Id,
                        eCouncilMembershipChangeType.Status,
                        eAppointmentStatus.TermExpired.GetDisplayName(),
                        eAppointmentStatus.Active.GetDisplayName(),
                        Trimmed(reason),
                        authority: null,
                        effectiveOn: (start ?? DateTime.UtcNow).Date,
                        label: "Reappointed",
                        actor: actor,
                        cancellationToken: cancellationToken);
                }

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Council member {Name}'s term moved from {Previous} to {New} by {Actor}.",
                    member.Name, Describe(previousEnd), Describe(end), actor);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to renew the term of council member {MemberId}.", id);
                return new ValidationResponse("An unexpected error occurred while renewing the member's term.");
            }
        }

        #endregion

        #region Reads

        /// <inheritdoc />
        public async Task<TraditionalCouncilMemberViewModel> GetTraditionalCouncilMemberAsync(
            Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            var member = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                m => m.Id == id, includes: MemberIncludes, cancellationToken: cancellationToken);

            return member == null ? null : ToViewModel(member);
        }

        /// <inheritdoc />
        public async Task<IEnumerable<TraditionalCouncilMemberViewModel>> GetAllTraditionalCouncilMembersAsync(
            CancellationToken cancellationToken = default)
            => await GetMembersAsync(cancellationToken: cancellationToken);

        /// <inheritdoc />
        public async Task<IEnumerable<TraditionalCouncilMemberViewModel>> GetMembersAsync(
            Guid? traditionalCouncilId = null,
            string search = null,
            eTraditionalCouncilMemberPosition? position = null,
            eAppointmentStatus? status = null,
            bool includeFormer = false,
            eCouncilAppointmentType? appointmentType = null,
            Guid? villageId = null,
            eCouncilTermFilter termFilter = eCouncilTermFilter.Any,
            CancellationToken cancellationToken = default)
        {
            var term = Trimmed(search);
            var village = Identifier(villageId);
            var today = DateTime.UtcNow.Date;

            var members = await _context.CouncilMembers.GetAllAsync<TraditionalCouncilMembers>(
                filter: m =>
                    (traditionalCouncilId == null || m.TraditionalCouncilId == traditionalCouncilId)
                    && (position == null || m.Position == position)
                    && (status == null || m.MembershipStatus == status)
                    && (includeFormer || m.IsActive)

                    // Requirement 63. Both of these became answerable only once the columns
                    // existed - appointment type in Phase C, the village in Phase D - which
                    // is why the filter bar had three controls and the requirement asked for
                    // five.
                    && (appointmentType == null || m.AppointmentType == appointmentType)
                    && (village == null || m.VillageId == village)

                    // Requirement 63's term, asked of the dates rather than of a column,
                    // because a term is not a state the record holds.
                    && (termFilter == eCouncilTermFilter.Any
                        || (termFilter == eCouncilTermFilter.Running
                            && m.TermEnd != null && m.TermEnd >= today)
                        || (termFilter == eCouncilTermFilter.Expired
                            && m.TermEnd != null && m.TermEnd < today)
                        || (termFilter == eCouncilTermFilter.OpenEnded
                            && m.TermStart != null && m.TermEnd == null)
                        || (termFilter == eCouncilTermFilter.NotRecorded
                            && m.TermStart == null))

                    && (term == null
                        || m.Name.Contains(term)
                        || m.MembershipReference.Contains(term)
                        || (m.IDNumber != null && m.IDNumber.Contains(term))
                        || (m.CommunityMember != null && m.CommunityMember.IDNumber.Contains(term))
                        || (m.Chief != null && m.Chief.IDNumber != null && m.Chief.IDNumber.Contains(term))
                        || (m.Headsman != null && m.Headsman.IDNumber != null
                            && m.Headsman.IDNumber.Contains(term))),
                includes: MemberIncludes,
                cancellationToken: cancellationToken);

            return members
                .OrderByDescending(m => m.IsActive)
                .ThenBy(m => m.Position)
                .ThenBy(m => m.Name)
                .Select(ToViewModel)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IEnumerable<CouncilMembershipChangeViewModel>> GetMembershipHistoryAsync(
            Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return Enumerable.Empty<CouncilMembershipChangeViewModel>();
            }

            // The membership is resolved first, and not for tidiness. The change table hangs
            // off a membership and carries no council of its own, so querying it straight by
            // membership identifier never passed through the membership's filters - and a
            // Phase H test caught exactly that: a clerk confined to one council could not open
            // another council's member but could still read their whole history, which names
            // the positions they held, who suspended them and why. Going through the parent is
            // what makes "reached through an entity that is already filtered" true rather than
            // merely plausible. GetMemberResponsibilitiesAsync already did this; this did not.
            var member = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                m => m.Id == id, cancellationToken: cancellationToken);

            if (member == null)
            {
                return Enumerable.Empty<CouncilMembershipChangeViewModel>();
            }

            var changes = await _context.CouncilMembershipChange.GetAllAsync<CouncilMembershipChange>(
                filter: c => c.TraditionalCouncilMemberId == id, cancellationToken: cancellationToken);

            return changes
                .OrderByDescending(c => c.EffectiveOn)
                .ThenByDescending(c => c.CreatedOn)
                .Select(c => new CouncilMembershipChangeViewModel
                {
                    Id = c.Id,
                    ChangeType = c.ChangeType,
                    ChangeTypeName = c.ChangeType.GetDisplayName(),
                    PreviousValue = c.PreviousValue,
                    NewValue = c.NewValue,
                    Reason = c.Reason,
                    Authority = c.Authority,
                    EffectiveOn = c.EffectiveOn,
                    RecordedBy = c.CreatedBy,
                    RecordedOn = c.CreatedOn,
                })
                .ToList();
        }

        /// <inheritdoc />
        public async Task<IEnumerable<VacantCouncilPositionViewModel>> GetVacantPositionsAsync(
            Guid traditionalCouncilId, CancellationToken cancellationToken = default)
        {
            if (traditionalCouncilId == Guid.Empty)
            {
                return Enumerable.Empty<VacantCouncilPositionViewModel>();
            }

            var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                c => c.Id == traditionalCouncilId, cancellationToken: cancellationToken);

            if (council == null)
            {
                return Enumerable.Empty<VacantCouncilPositionViewModel>();
            }

            var members = await _context.CouncilMembers.GetAllAsync<TraditionalCouncilMembers>(
                filter: m => m.TraditionalCouncilId == traditionalCouncilId,
                cancellationToken: cancellationToken);

            var vacancies = new List<VacantCouncilPositionViewModel>();

            foreach (var position in CouncilPositionRules.SingleOccupantPositions)
            {
                if (members.Any(m => m.Position == position && !EndsMembership(m.MembershipStatus)))
                {
                    continue;
                }

                // Whoever held it last, so the screen can say what happened rather than only
                // that nobody is there.
                var last = members
                    .Where(m => m.Position == position)
                    .OrderByDescending(m => m.ModifiedOn)
                    .FirstOrDefault();

                vacancies.Add(new VacantCouncilPositionViewModel
                {
                    TraditionalCouncilId = traditionalCouncilId,
                    TraditionalCouncilName = council.Name,
                    Position = position,
                    PositionName = position.GetDisplayName(),
                    PreviousHolder = last?.Name,
                    EndedBecause = last == null ? null : last.MembershipStatus.GetDisplayName(),
                    VacantSince = last?.ModifiedOn.Date,
                });
            }

            await AddEmptyOrdinarySeatsAsync(
                traditionalCouncilId, council.Name, members, vacancies, cancellationToken);

            return vacancies;
        }

        /// <summary>
        /// Adds the empty ordinary seats — the other half of requirement 41 — to a council's
        /// vacancies.
        /// </summary>
        /// <param name="traditionalCouncilId">The council.</param>
        /// <param name="councilName">Its name, for display.</param>
        /// <param name="members">Its memberships, serving and ended.</param>
        /// <param name="vacancies">The named-office vacancies already found, added to in place.</param>
        /// <param name="cancellationToken">A cancellation token.</param>
        /// <remarks>
        /// <para>
        /// A vacancy among ordinary seats could not be expressed at all until requirement 67
        /// recorded what size a council was determined to have. Nothing in code can work that
        /// size out: it comes from a formula published against the size of the community, so
        /// where no size has been recorded this adds nothing. That is deliberate — no row is a
        /// truthful answer to "how many seats are empty?" when nobody has said how many seats
        /// there are, and it is very different from answering "none".
        /// </para>
        /// <para>
        /// <b>Why the named offices are subtracted.</b> The determined size counts the whole
        /// council, office-holders included, so a vacant chairpersonship is already part of the
        /// shortfall. Listing it as a vacant office and then counting it again among the
        /// ordinary seats would tell a council it has one more empty seat than it has. What is
        /// left after subtracting the offices already listed is the seats that are nobody's
        /// office in particular.
        /// </para>
        /// <para>
        /// <b>Why it is derived and never stored.</b> The same reason the offices are: a stored
        /// seat count is a second thing to keep in step with the memberships, and it would be
        /// wrong from the first appointment nobody remembered to adjust it for.
        /// </para>
        /// </remarks>
        private async Task AddEmptyOrdinarySeatsAsync(
            Guid traditionalCouncilId,
            string councilName,
            IEnumerable<TraditionalCouncilMembers> members,
            List<VacantCouncilPositionViewModel> vacancies,
            CancellationToken cancellationToken)
        {
            var rule = await _context.CouncilCompositionRule.GetEntityAsync<CouncilCompositionRule>(
                r => r.TraditionalCouncilId == traditionalCouncilId,
                cancellationToken: cancellationToken);

            if (rule?.MaximumMembers == null)
            {
                return;
            }

            var serving = members.Count(m => !EndsMembership(m.MembershipStatus));

            var empty = rule.MaximumMembers.Value - serving - vacancies.Count;

            if (empty <= 0)
            {
                return;
            }

            vacancies.Add(new VacantCouncilPositionViewModel
            {
                TraditionalCouncilId = traditionalCouncilId,
                TraditionalCouncilName = councilName,
                Position = eTraditionalCouncilMemberPosition.Member,
                PositionName = eTraditionalCouncilMemberPosition.Member.GetDisplayName(),
                Seats = empty,
                IsOrdinarySeat = true,
            });
        }

        /// <inheritdoc />
        public async Task<IEnumerable<TraditionalCouncilMemberViewModel>> GetExpiredTermsAsync(
            Guid? traditionalCouncilId = null, CancellationToken cancellationToken = default)
        {
            var today = DateTime.UtcNow.Date;

            // Requirement 51. Derived rather than stored: a term with an end date in the past
            // has expired whether or not anyone has got round to recording it, so this finds
            // the members nobody has acted on yet as well as the ones already marked.
            var members = await _context.CouncilMembers.GetAllAsync<TraditionalCouncilMembers>(
                filter: m =>
                    (traditionalCouncilId == null || m.TraditionalCouncilId == traditionalCouncilId)
                    && m.TermEnd != null
                    && m.TermEnd < today
                    && (m.MembershipStatus == eAppointmentStatus.Active
                        || m.MembershipStatus == eAppointmentStatus.Suspended
                        || m.MembershipStatus == eAppointmentStatus.TermExpired),
                includes: MemberIncludes,
                cancellationToken: cancellationToken);

            return members
                .OrderBy(m => m.TermEnd)
                .Select(ToViewModel)
                .ToList();
        }

        /// <inheritdoc />
        public async Task<CouncilCompositionViewModel> GetCompositionAsync(
            Guid traditionalCouncilId, CancellationToken cancellationToken = default)
        {
            if (traditionalCouncilId == Guid.Empty)
            {
                return null;
            }

            var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                c => c.Id == traditionalCouncilId, cancellationToken: cancellationToken);

            if (council == null)
            {
                return null;
            }

            // Requirement 66's representation and demographics are read off the member's
            // village and the records that hold the person, so the counts need the same
            // navigations the register does.
            var members = await _context.CouncilMembers.GetAllAsync<TraditionalCouncilMembers>(
                filter: m => m.TraditionalCouncilId == traditionalCouncilId,
                includes: MemberIncludes,
                asNoTracking: true,
                cancellationToken: cancellationToken);

            var today = DateTime.UtcNow.Date;
            var serving = members.Where(m => !EndsMembership(m.MembershipStatus)).ToList();

            var villages = (await _context.Village.GetAllAsync<Village>(
                filter: v => v.TraditionalCouncilId == traditionalCouncilId && v.IsActive,
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<Village>();

            // Read for the determined size alone. The register has to be able to say "nobody
            // has recorded how many seats this council has" rather than silently showing no
            // empty ordinary seats, which reads as a council at full strength.
            var compositionRule = await _context.CouncilCompositionRule.GetEntityAsync<CouncilCompositionRule>(
                r => r.TraditionalCouncilId == traditionalCouncilId,
                cancellationToken: cancellationToken);

            return new CouncilCompositionViewModel
            {
                DeterminedSize = compositionRule?.MaximumMembers,
                TraditionalCouncilId = traditionalCouncilId,
                TraditionalCouncilName = council.Name,
                ActiveMembers = serving.Count,
                FormerMembers = members.Count - serving.Count,
                SuspendedMembers = serving.Count(m => m.MembershipStatus == eAppointmentStatus.Suspended),
                ExpiredTerms = serving.Count(m => m.TermEnd != null && m.TermEnd < today),
                RegisteredResidents = serving.Count(m => m.CommunityMemberId != null),
                Vacancies = (await GetVacantPositionsAsync(traditionalCouncilId, cancellationToken)).ToList(),
                ByPosition = Enum.GetValues(typeof(eTraditionalCouncilMemberPosition))
                    .Cast<eTraditionalCouncilMemberPosition>()
                    .Select(p => new CouncilPositionCountViewModel
                    {
                        Position = p,
                        PositionName = p.GetDisplayName(),
                        Count = serving.Count(m => m.Position == p),
                        IsSingleOccupant = p.IsSingleOccupant(),
                    })
                    .Where(p => p.Count > 0 || p.IsSingleOccupant)
                    .ToList(),

                // Requirements 10 and 66. Every route is listed, including the ones nobody
                // holds, because "no member is here ex officio" is itself a fact about the
                // council's composition.
                ByAppointmentType = Enum.GetValues(typeof(eCouncilAppointmentType))
                    .Cast<eCouncilAppointmentType>()
                    .Select(t => new CouncilAppointmentTypeCountViewModel
                    {
                        AppointmentType = t,
                        AppointmentTypeName = t.GetDisplayName(),
                        Count = serving.Count(m => m.AppointmentType == t),
                    })
                    .ToList(),

                TraditionalLeaders = serving.Count(m => m.ChiefId != null || m.HeadsmanId != null),

                // Requirement 67. The council's own ChiefId is the authority on who its senior
                // traditional leader is, so the question is whether a serving membership
                // points at that chief - not whether any leader at all is seated, which
                // headmen would also satisfy. A council with no chief recorded cannot have his
                // seat checked, and says so rather than reporting him absent.
                SeniorTraditionalLeaderSeated = council.ChiefId != null
                    && serving.Any(m => m.ChiefId == council.ChiefId),

                ByVillage = villages
                    .Select(v => new CouncilVillageRepresentationViewModel
                    {
                        VillageId = v.Id,
                        VillageName = v.Name,
                        Members = serving.Count(m => m.VillageId == v.Id),
                    })
                    .OrderBy(v => v.Members)
                    .ThenBy(v => v.VillageName)
                    .ToList(),

                WithoutVillage = serving.Count(m => m.VillageId == null),

                Demographics = Describe(serving, today),
            };
        }

        /// <summary>
        /// Summarises the demographics of a council's serving members.
        /// </summary>
        /// <param name="serving">The serving memberships, with their people loaded.</param>
        /// <param name="today">The date against which ages are worked out.</param>
        /// <returns>The demographics, saying how much is not recorded.</returns>
        /// <remarks>
        /// Requirement 66. Each fact is taken from the record that owns it: gender from a
        /// registered resident's record or a chief's, race, disability, age and years of
        /// dwellership from a resident's only. Nothing is inferred from an identification
        /// number. A member this system knows nowhere else contributes to
        /// <see cref="CouncilDemographicsViewModel.NotRecorded"/> and to no breakdown, so the
        /// percentages a screen works out from these counts are honest about their
        /// denominator.
        /// </remarks>
        private static CouncilDemographicsViewModel Describe(
            IReadOnlyCollection<TraditionalCouncilMembers> serving, DateTime today)
        {
            var residents = serving
                .Select(m => m.CommunityMember)
                .Where(c => c != null)
                .ToList();

            // Gender is the one fact a chief's record also holds, so it has a wider base than
            // the rest and its own denominator.
            var genders = residents
                .Select(c => c.Gender)
                .Concat(serving.Where(m => m.Chief != null).Select(m => m.Chief.Gender))
                .ToList();

            // CommunityMember.YearOfDwellership is a calendar YEAR - it is fed from the
            // community member form's "year of occupancy" - so it has to be turned into a
            // length of time before it can be described as one. A year in the future is a
            // capture error and is left out rather than counted as a negative stay.
            var years = residents
                .Where(c => c.YearOfDwellership > 0 && c.YearOfDwellership <= today.Year)
                .Select(c => today.Year - c.YearOfDwellership)
                .OrderBy(y => y)
                .ToList();

            var ages = residents
                .Where(c => c.DateOfBirth != default && c.DateOfBirth <= today)
                .Select(c => Age(c.DateOfBirth, today))
                .ToList();

            return new CouncilDemographicsViewModel
            {
                Known = genders.Count,
                NotRecorded = serving.Count - genders.Count,
                Women = genders.Count(g => g == eGender.Female),
                Men = genders.Count(g => g == eGender.Male),
                OtherGender = genders.Count(g => g != eGender.Female && g != eGender.Male),

                OnResidentsRegister = residents.Count,
                LivingWithDisability = residents.Count(c => c.IsDisabled),

                AgeKnown = ages.Count,
                ByAgeBand = AgeBands
                    .Select(b => new CouncilAgeBandViewModel
                    {
                        Band = b.Label,
                        Count = ages.Count(a => a >= b.From && a <= b.To),
                    })
                    .Where(b => b.Count > 0)
                    .ToList(),

                ByRace = residents
                    .GroupBy(c => c.Race)
                    .Select(g => new CouncilRaceCountViewModel
                    {
                        Race = g.Key,
                        RaceName = g.Key.GetDisplayName(),
                        Count = g.Count(),
                    })
                    .OrderByDescending(r => r.Count)
                    .ThenBy(r => r.RaceName)
                    .ToList(),

                // The median, not the mean. One member of sixty years' standing would pull an
                // average away from anything that describes the council. With an even number
                // of members the two middle values are averaged, which is what a median is;
                // taking the upper of the two is a councils-of-two-members answer that is
                // quietly wrong and quietly biased upwards.
                MedianYearsOfDwellership = Median(years),
            };
        }

        /// <summary>Returns the median of an ascending list of whole numbers.</summary>
        /// <param name="ascending">The values, already sorted ascending.</param>
        /// <returns>The median, or null when there is nothing to take it of.</returns>
        /// <remarks>
        /// Rounded away from zero on an even count, so a council split between nine and ten
        /// years reports ten rather than nine: these are whole years, and rounding down would
        /// consistently understate how long the members have been there.
        /// </remarks>
        private static int? Median(IReadOnlyList<int> ascending)
        {
            if (ascending.Count == 0)
            {
                return null;
            }

            var middle = ascending.Count / 2;

            return ascending.Count % 2 == 1
                ? ascending[middle]
                : (int)Math.Round((ascending[middle - 1] + ascending[middle]) / 2d, MidpointRounding.AwayFromZero);
        }

        /// <summary>Returns somebody's age in whole years.</summary>
        /// <param name="dateOfBirth">The date of birth.</param>
        /// <param name="today">The date to work it out against.</param>
        /// <returns>The age in years.</returns>
        private static int Age(DateTime dateOfBirth, DateTime today)
        {
            var age = today.Year - dateOfBirth.Year;

            return dateOfBirth.Date > today.AddYears(-age) ? age - 1 : age;
        }

        /// <inheritdoc />
        public async Task<CouncilMemberPlaceChoicesViewModel> GetPlaceChoicesAsync(
            Guid traditionalCouncilId,
            Guid? excluding = null,
            CancellationToken cancellationToken = default)
        {
            var choices = new CouncilMemberPlaceChoicesViewModel
            {
                TraditionalCouncilId = traditionalCouncilId,
            };

            if (traditionalCouncilId == Guid.Empty)
            {
                return choices;
            }

            var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                c => c.Id == traditionalCouncilId, cancellationToken: cancellationToken);

            if (council == null)
            {
                return choices;
            }

            var villages = (await _context.Village.GetAllAsync<Village>(
                filter: v => v.TraditionalCouncilId == traditionalCouncilId && v.IsActive,
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<Village>();

            var villageIds = villages.Select(v => v.Id).ToList();

            var sections = villageIds.Count == 0
                ? new List<VillageSection>()
                : (await _context.VillageSection.GetAllAsync<VillageSection>(
                    filter: s => villageIds.Contains(s.VillageId) && s.IsActive,
                    asNoTracking: true,
                    cancellationToken: cancellationToken)) ?? new List<VillageSection>();

            // The wards a council covers are recorded against the council, not derived from
            // its villages, so this is the only list that answers requirement 7's ward.
            var covered = (await _context.TraditionalCouncilMunicipalWard
                .GetAllAsync<TraditionalCouncilMunicipalWard>(
                    filter: w => w.TraditionalCouncilId == traditionalCouncilId && w.IsActive,
                    includes: "Ward,Ward.Municipality",
                    asNoTracking: true,
                    cancellationToken: cancellationToken)) ?? new List<TraditionalCouncilMunicipalWard>();

            var offices = (await _context.Office.GetAllAsync<TraditionalCouncilOffice>(
                filter: o => o.TraditionalCouncilId == traditionalCouncilId && o.IsActive,
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<TraditionalCouncilOffice>();

            var residents = await GetResidentChoicesAsync(traditionalCouncilId, cancellationToken);

            choices = choices with
            {
                Villages = villages
                    .Select(v => new SelectViewModel { Id = v.Id, DisplayText = v.Name })
                    .OrderBy(v => v.DisplayText)
                    .ToList(),
                Sections = sections
                    .Select(s => new CouncilMemberSectionChoiceViewModel
                    {
                        Id = s.Id,
                        DisplayText = s.SectionName ?? s.Name,
                        VillageId = s.VillageId,
                    })
                    .OrderBy(s => s.DisplayText)
                    .ToList(),
                Wards = covered
                    .Where(w => w.Ward != null)
                    .Select(w => new SelectViewModel { Id = w.WardId, DisplayText = DescribeWard(w.Ward) })
                    .OrderBy(w => w.DisplayText)
                    .ToList(),
                Offices = offices
                    .Select(o => new SelectViewModel { Id = o.Id, DisplayText = o.Name })
                    .OrderBy(o => o.DisplayText)
                    .ToList(),
                Leaders = await GetLeaderChoicesAsync(council, excluding, cancellationToken),
                Residents = residents,
            };

            return choices;
        }

        /// <summary>
        /// Returns the registered residents who may be appointed to one council.
        /// </summary>
        /// <param name="traditionalCouncilId">The council being appointed to.</param>
        /// <param name="villageIds">The identifiers of that council's villages.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The residents to offer, the council's own first.</returns>
        /// <remarks>
        /// <para>
        /// This list used to be every resident in the tenant, with nothing to say which council
        /// any of them lived under. Driving the screens as a clerk confined to one council
        /// showed what that meant: a resident of another council's village offered by name,
        /// indistinguishable from the clerk's own people, and accepted by the save path, which
        /// never checked either.
        /// </para>
        /// <para>
        /// A confined user is offered the council's own residents and nobody else. For anybody
        /// else the outsiders are still offered - Phase D settled that the village a member
        /// answers for is not where they live, and removing the possibility outright would
        /// decide a question about traditional councils that has not been asked here - but they
        /// are labelled with the council they live under, which is the part that was missing.
        /// Offering a name silently is what made this a leak; offering it marked is a choice.
        /// </para>
        /// </remarks>
        private async Task<IReadOnlyList<SelectViewModel>> GetResidentChoicesAsync(
            Guid traditionalCouncilId,
            CancellationToken cancellationToken)
        {
            // Every village of this council, active or not, and deliberately not the picker's
            // list of villages. Whether a village may still be *chosen* as the area a member
            // answers for is a different question from whose resident somebody is: a person
            // living in a village the council has since marked inactive is still the council's
            // resident, and the first cut of this got that wrong. Driving the register found it
            // — two of Bakoena's own residents were being offered back to Bakoena labelled as
            // outsiders, because their village had IsActive = 0.
            var ownVillages = (await _context.Village.GetAllAsync<Village>(
                filter: v => v.TraditionalCouncilId == traditionalCouncilId,
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<Village>();

            var villageIds = ownVillages.Select(v => v.Id).ToList();

            var own = villageIds.Count == 0
                ? new List<CommunityMember>()
                : (await _context.CommunityMembers.GetAllAsync<CommunityMember>(
                    filter: m => villageIds.Contains(m.VillageId) && m.IsActive,
                    asNoTracking: true,
                    cancellationToken: cancellationToken)) ?? new List<CommunityMember>();

            var choices = own
                .Select(m => new SelectViewModel
                {
                    Id = m.Id,
                    DisplayText = PersonValidation.ToDisplayName(m),
                })
                .OrderBy(m => m.DisplayText)
                .ToList();

            if (_councilContext?.IsCouncilScoped == true)
            {
                return choices;
            }

            var outsiders = (await _context.CommunityMembers.GetAllAsync<CommunityMember>(
                filter: m => !villageIds.Contains(m.VillageId) && m.IsActive,
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<CommunityMember>();

            // The council each outsider lives under, resolved through their village rather than
            // by including Village.TraditionalCouncil on the query above.
            //
            // That include is how this was first written and it was quietly wrong. The
            // navigation is required, so EF joins it rather than left-joins it, and
            // TraditionalCouncil *is* council-filtered — which meant that under confinement the
            // outsiders disappeared through the join rather than because of the guard above.
            // Proven by probe: two residents, two with Village included, one with
            // Village.TraditionalCouncil. The leak was being closed by a side effect of a join,
            // the guard was untested, and dropping the include to save a join would have
            // reopened it with nothing failing. Two cheap reads instead, and the guard is the
            // only thing holding the door.
            var allVillages = (await _context.Village.GetAllAsync<Village>(
                asNoTracking: true, cancellationToken: cancellationToken)) ?? new List<Village>();

            var allCouncils = (await _context.TraditionalCouncil
                .GetAllAsync<Domain.Entities.TraditionalCouncil>(
                    asNoTracking: true, cancellationToken: cancellationToken))
                ?? new List<Domain.Entities.TraditionalCouncil>();

            var councilNameByVillage = allVillages
                .GroupBy(v => v.Id)
                .ToDictionary(
                    g => g.Key,
                    g => allCouncils.FirstOrDefault(c => c.Id == g.First().TraditionalCouncilId)?.Name);

            choices.AddRange(outsiders
                .Select(m => new SelectViewModel
                {
                    Id = m.Id,
                    DisplayText = PersonValidation.ToDisplayName(m)
                        + " — "
                        + (councilNameByVillage.TryGetValue(m.VillageId, out var name)
                            && !string.IsNullOrWhiteSpace(name)
                                ? name
                                : "another council"),
                })
                .OrderBy(m => m.DisplayText));

            return choices;
        }

        /// <summary>
        /// Returns the traditional leaders who may hold a membership of one council.
        /// </summary>
        /// <param name="council">The council.</param>
        /// <param name="excluding">A membership whose own leader is still to be offered.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The council's senior traditional leader and his headmen.</returns>
        /// <remarks>
        /// Requirement 28. A leader already holding a current membership of this council is
        /// left out: the filtered unique indexes would refuse a second one, so offering them
        /// would be offering a refusal. The membership being edited is the exception - its own
        /// leader has to stay in the list or the form would appear to have lost him.
        /// </remarks>
        private async Task<IReadOnlyList<CouncilMemberLeaderChoiceViewModel>> GetLeaderChoicesAsync(
            Domain.Entities.TraditionalCouncil council,
            Guid? excluding,
            CancellationToken cancellationToken)
        {
            var leaders = new List<CouncilMemberLeaderChoiceViewModel>();

            if (council.ChiefId == null)
            {
                return leaders;
            }

            // Not filtered on IsActive. The council's own ChiefId is the authority on who its
            // senior traditional leader is, and ResolveLeaderIdentityAsync accepts him on
            // exactly that basis - so filtering here would offer less than the save accepts,
            // which is the one way these two are allowed to differ and the one way they
            // must not.
            var chief = await _context.Chief.GetEntityAsync<Chief>(
                c => c.Id == council.ChiefId, cancellationToken: cancellationToken);

            if (chief == null)
            {
                return leaders;
            }

            var headmen = (await _context.Headsmen.GetAllAsync<Headsman>(
                filter: h => h.ChiefId == chief.Id && h.IsActive,
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<Headsman>();

            var taken = (await _context.CouncilMembers.GetAllAsync<TraditionalCouncilMembers>(
                filter: m => m.TraditionalCouncilId == council.Id
                             && m.IsActive
                             && (m.ChiefId != null || m.HeadsmanId != null)
                             && (excluding == null || m.Id != excluding),
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<TraditionalCouncilMembers>();

            var seated = taken
                .SelectMany(m => new[] { m.ChiefId, m.HeadsmanId })
                .Where(id => id != null)
                .Select(id => id.Value)
                .ToHashSet();

            if (!seated.Contains(chief.Id))
            {
                leaders.Add(new CouncilMemberLeaderChoiceViewModel
                {
                    Id = chief.Id,
                    DisplayText = PersonValidation.ToDisplayName(chief),
                    IsSeniorTraditionalLeader = true,
                });
            }

            leaders.AddRange(headmen
                .Where(h => !seated.Contains(h.Id))
                .Select(h => new CouncilMemberLeaderChoiceViewModel
                {
                    Id = h.Id,
                    DisplayText = PersonValidation.ToDisplayName(h),
                    IsSeniorTraditionalLeader = false,
                })
                .OrderBy(h => h.DisplayText));

            return leaders;
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Checks the posted shape of a membership before anything is looked up.
        /// </summary>
        /// <param name="model">The posted membership.</param>
        /// <param name="requirePosition">Whether the position must be a defined value.</param>
        /// <returns>A failed response describing the first problem, or a successful one.</returns>
        private static ValidationResponse ValidateShape(
            TraditionalCouncilMemberViewModel model, bool requirePosition = true)
        {
            if (model.TraditionalCouncilId == Guid.Empty)
            {
                return new ValidationResponse("A traditional council must be selected.");
            }

            if (requirePosition && !Enum.IsDefined(typeof(eTraditionalCouncilMemberPosition), model.Position))
            {
                return new ValidationResponse("A valid council position must be selected.");
            }

            // Requirement 10. An undefined ordinal reaches here only from a tampered form, but
            // storing it would show the member with no appointment route at all.
            if (!Enum.IsDefined(typeof(eCouncilAppointmentType), model.AppointmentType))
            {
                return new ValidationResponse("A valid appointment type must be selected.");
            }

            if (Trimmed(model.AppointmentMethod)?.Length > 256)
            {
                return new ValidationResponse("An appointment method cannot be longer than 256 characters.");
            }

            if (model.AppointmentDate == default)
            {
                return new ValidationResponse("An appointment or election date is required.");
            }

            if (model.AppointmentDate.Date > DateTime.UtcNow.Date)
            {
                return new ValidationResponse("The appointment or election date cannot be in the future.");
            }

            if (model.TermStart != null && model.TermEnd != null
                && model.TermEnd.Value.Date <= model.TermStart.Value.Date)
            {
                return new ValidationResponse("A term of office must end after it commences.");
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Works out who the member is, from the resident record or from the membership's own
        /// particulars, and refuses to take both.
        /// </summary>
        /// <param name="model">The posted membership.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The resolved display name and identification number, or a failure.</returns>
        /// <remarks>
        /// Requirements 2 and 3. The registration form used to offer a community member
        /// dropdown <i>and</i> a free-text name box, and the service stored both, so one
        /// person's name was held in two places with nothing keeping them in step. Taking one
        /// or the other is what makes the duplication the requirement forbids impossible
        /// rather than merely discouraged.
        /// </remarks>
        private async Task<(ValidationResponse Response, string DisplayName, string IdNumber)> ResolveIdentityAsync(
            TraditionalCouncilMemberViewModel model, CancellationToken cancellationToken)
        {
            var hasOwnParticulars =
                !string.IsNullOrWhiteSpace(model.FullName)
                || !string.IsNullOrWhiteSpace(model.LastName)
                || !string.IsNullOrWhiteSpace(model.IDNumber);

            var hasResident = model.CommunityMemberId != null && model.CommunityMemberId != Guid.Empty;
            var hasChief = model.ChiefId != null && model.ChiefId != Guid.Empty;
            var hasHeadman = model.HeadsmanId != null && model.HeadsmanId != Guid.Empty;

            // Requirement 28 added a third identity source, which means three ways to end up
            // with two accounts of one person's name instead of one.
            if (new[] { hasResident, hasChief, hasHeadman }.Count(x => x) > 1)
            {
                return (
                    new ValidationResponse(
                        "A membership is held by one person. Name the registered resident, the senior "
                        + "traditional leader, or the headman - not more than one of them."),
                    null,
                    null);
            }

            if (hasChief || hasHeadman)
            {
                return await ResolveLeaderIdentityAsync(
                    model, hasChief, hasOwnParticulars, cancellationToken);
            }

            if (hasResident)
            {
                if (hasOwnParticulars)
                {
                    return (
                        new ValidationResponse(
                            "This member is a registered community member, so their name and identification "
                            + "number come from their community record. Leave those fields empty, or clear the "
                            + "community member to capture the details here."),
                        null,
                        null);
                }

                var resident = await _context.CommunityMembers.GetEntityAsync<CommunityMember>(
                    c => c.Id == model.CommunityMemberId, cancellationToken: cancellationToken);

                // Phase H, second pass. A confined user cannot reach a resident living under
                // another council, and the read above is where that is now settled: the
                // council query filter applies to CommunityMember, so the row simply is not
                // there and this is the refusal they get.
                //
                // There used to be an explicit guard here that loaded the resident's village,
                // compared councils and refused by name - "that resident does not live in a
                // village under your traditional council". It is gone because the filter makes
                // it unreachable, and a guard that cannot fire is worse than no guard: it reads
                // like the thing doing the work. Two reasons not to mourn the message:
                //
                //   - "Not found" is the better answer to a confined user. Naming the person
                //     and their council confirms that somebody with that identifier exists and
                //     says where they live, which is the disclosure being prevented.
                //   - The filter covers every read of a resident, not this one path. The guard
                //     covered appointment and nothing else.
                //
                // Phase D's latitude is untouched, and for the reason it always rested on:
                // what Phase H says is who may *act*, not who may be appointed. An unconfined
                // administrator sees every resident, so they may still appoint somebody living
                // outside the council's area - with the outsiders labelled in the picker -
                // because "no council may appoint an outsider" is a rule about traditional
                // councils that nobody here has stated.
                if (resident == null)
                {
                    return (new ValidationResponse("The community member was not found."), null, null);
                }

                return (new ValidationResponse(), PersonValidation.ToDisplayName(resident), resident.IDNumber);
            }

            if (!hasOwnParticulars)
            {
                return (
                    new ValidationResponse(
                        "Select the registered community member or traditional leader being appointed, "
                        + "or capture the member's name and identification number."),
                    null,
                    null);
            }

            var names = PersonValidation.ValidateNames(
                model.FullName, model.LastName, model.IDNumber, model.IsForeigner);

            if (names.IsError)
            {
                return (names, null, null);
            }

            var display = string.Join(
                " ",
                new[] { model.Title.GetDisplayName(), Trimmed(model.FullName), Trimmed(model.LastName) }
                    .Where(p => !string.IsNullOrWhiteSpace(p)));

            return (new ValidationResponse(), display, Trimmed(model.IDNumber));
        }

        /// <summary>
        /// Works out who the member is from the traditional leader's own record.
        /// </summary>
        /// <param name="model">The posted membership.</param>
        /// <param name="isChief">Whether the leader is the senior traditional leader.</param>
        /// <param name="hasOwnParticulars">Whether the post also carried a name of its own.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The resolved display name and identification number, or a failure.</returns>
        /// <remarks>
        /// Requirement 28. The leader must belong to this council: the chief is the council's
        /// own, and a headman's only relationship to a council is that he serves under its
        /// chief. Without those checks the link would be a free-text join - one council's
        /// membership pointing at another's leader - which is worse than no link, because it
        /// would read as authoritative.
        /// </remarks>
        private async Task<(ValidationResponse Response, string DisplayName, string IdNumber)> ResolveLeaderIdentityAsync(
            TraditionalCouncilMemberViewModel model,
            bool isChief,
            bool hasOwnParticulars,
            CancellationToken cancellationToken)
        {
            if (hasOwnParticulars)
            {
                return (
                    new ValidationResponse(
                        "This membership is held by a traditional leader, so their name and identification "
                        + "number come from their own record. Leave those fields empty, or clear the leader "
                        + "to capture the details here."),
                    null,
                    null);
            }

            var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                c => c.Id == model.TraditionalCouncilId, cancellationToken: cancellationToken);

            if (council == null)
            {
                return (new ValidationResponse("The traditional council was not found."), null, null);
            }

            if (isChief)
            {
                var chief = await _context.Chief.GetEntityAsync<Chief>(
                    c => c.Id == model.ChiefId, cancellationToken: cancellationToken);

                if (chief == null)
                {
                    return (new ValidationResponse("The senior traditional leader was not found."), null, null);
                }

                if (council.ChiefId != chief.Id)
                {
                    return (
                        new ValidationResponse(
                            $"{chief.Name} is not the senior traditional leader of {council.Name}, so they "
                            + "cannot hold a membership of it as one."),
                        null,
                        null);
                }

                return (new ValidationResponse(), PersonValidation.ToDisplayName(chief), chief.IDNumber);
            }

            var headman = await _context.Headsmen.GetEntityAsync<Headsman>(
                h => h.Id == model.HeadsmanId, cancellationToken: cancellationToken);

            if (headman == null)
            {
                return (new ValidationResponse("The headman was not found."), null, null);
            }

            if (council.ChiefId == null || headman.ChiefId != council.ChiefId)
            {
                return (
                    new ValidationResponse(
                        $"That headman does not serve under the senior traditional leader of {council.Name}, "
                        + "so they cannot hold a membership of it as one."),
                    null,
                    null);
            }

            // A headman who has left office is not appointed to the council as a headman.
            // GetLeaderChoicesAsync leaves such a headman out of the picker, and the two have
            // to agree, or the picker offers what the save refuses.
            if (!headman.IsActive)
            {
                return (
                    new ValidationResponse(
                        $"{PersonValidation.ToDisplayName(headman)} no longer serves as a headman, so they "
                        + "cannot be appointed to the council as one."),
                    null,
                    null);
            }

            return (new ValidationResponse(), PersonValidation.ToDisplayName(headman), headman.IDNumber);
        }

        /// <summary>
        /// Checks the places and the office a membership is associated with, and that each one
        /// belongs where the membership does.
        /// </summary>
        /// <param name="model">The posted membership.</param>
        /// <param name="councilId">The council the membership is on.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A <see cref="ValidationResponse"/> describing the outcome.</returns>
        /// <remarks>
        /// Requirements 7 and 25. All four are optional, and the point of the method is that
        /// an association which is <i>set</i> has to make sense: a village of this council, a
        /// section of that village, a ward the council actually covers, an office of this
        /// council. A dropdown filters these on screen, but a posted form is not a dropdown.
        /// </remarks>
        private async Task<ValidationResponse> ValidatePlacesAsync(
            TraditionalCouncilMemberViewModel model,
            Guid councilId,
            CancellationToken cancellationToken)
        {
            if (model.VillageSectionId != null && model.VillageSectionId != Guid.Empty
                && (model.VillageId == null || model.VillageId == Guid.Empty))
            {
                return new ValidationResponse(
                    "A section belongs to a village, so name the village as well.");
            }

            if (model.VillageId != null && model.VillageId != Guid.Empty)
            {
                var village = await _context.Village.GetEntityAsync<Village>(
                    v => v.Id == model.VillageId, cancellationToken: cancellationToken);

                if (village == null)
                {
                    return new ValidationResponse("The village was not found.");
                }

                if (village.TraditionalCouncilId != councilId)
                {
                    return new ValidationResponse(
                        $"{village.Name} belongs to another traditional council, so a member of this one "
                        + "cannot be associated with it.");
                }
            }

            if (model.VillageSectionId != null && model.VillageSectionId != Guid.Empty)
            {
                var section = await _context.VillageSection.GetEntityAsync<VillageSection>(
                    s => s.Id == model.VillageSectionId, cancellationToken: cancellationToken);

                if (section == null)
                {
                    return new ValidationResponse("The section was not found.");
                }

                // The section already knows its village, so the two are checked against each
                // other rather than the posted pair being trusted.
                if (section.VillageId != model.VillageId)
                {
                    return new ValidationResponse(
                        $"{section.SectionName} is not a section of the village named.");
                }
            }

            if (model.WardId != null && model.WardId != Guid.Empty)
            {
                var covered = await _context.TraditionalCouncilMunicipalWard
                    .DoesEntityExistAsync<TraditionalCouncilMunicipalWard>(
                        w => w.TraditionalCouncilId == councilId
                            && w.WardId == model.WardId
                            && w.IsActive,
                        cancellationToken);

                if (!covered)
                {
                    return new ValidationResponse(
                        "That municipal ward is not one this traditional council covers. Record the ward "
                        + "against the council first.");
                }
            }

            if (model.TraditionalCouncilOfficeId != null && model.TraditionalCouncilOfficeId != Guid.Empty)
            {
                var office = await _context.Office.GetEntityAsync<TraditionalCouncilOffice>(
                    o => o.Id == model.TraditionalCouncilOfficeId, cancellationToken: cancellationToken);

                if (office == null)
                {
                    return new ValidationResponse("The council office was not found.");
                }

                if (office.TraditionalCouncilId != councilId)
                {
                    return new ValidationResponse(
                        $"{office.Name} belongs to another traditional council.");
                }
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Finds a current membership of the same council held by the same person.
        /// </summary>
        /// <param name="councilId">The council.</param>
        /// <param name="communityMemberId">The resident, when the member is one.</param>
        /// <param name="idNumber">The identification number, when the member is not a resident.</param>
        /// <param name="excluding">A membership to disregard, when correcting one.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The clashing membership, or null.</returns>
        /// <remarks>
        /// Requirement 21, and the thing the old misdirected check was reaching for. Matched
        /// on whichever identity source the membership carries - the resident link, the
        /// senior traditional leader, the headman - and on the identification number when it
        /// carries none of them, because those are the ways this system knows a person. Each
        /// is also enforced by a filtered unique index, so two concurrent registrations
        /// cannot both pass this check and then both save.
        /// </remarks>
        private async Task<TraditionalCouncilMembers> FindActiveMembershipAsync(
            Guid councilId,
            Guid? communityMemberId,
            Guid? chiefId,
            Guid? headsmanId,
            string idNumber,
            Guid? excluding,
            CancellationToken cancellationToken)
        {
            if (communityMemberId != null && communityMemberId != Guid.Empty)
            {
                return await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                    m => m.TraditionalCouncilId == councilId
                         && m.CommunityMemberId == communityMemberId
                         && m.IsActive
                         && (excluding == null || m.Id != excluding),
                    cancellationToken: cancellationToken);
            }

            if (chiefId != null && chiefId != Guid.Empty)
            {
                return await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                    m => m.TraditionalCouncilId == councilId
                         && m.ChiefId == chiefId
                         && m.IsActive
                         && (excluding == null || m.Id != excluding),
                    cancellationToken: cancellationToken);
            }

            if (headsmanId != null && headsmanId != Guid.Empty)
            {
                return await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                    m => m.TraditionalCouncilId == councilId
                         && m.HeadsmanId == headsmanId
                         && m.IsActive
                         && (excluding == null || m.Id != excluding),
                    cancellationToken: cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(idNumber))
            {
                return null;
            }

            return await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                m => m.TraditionalCouncilId == councilId
                     && m.IDNumber == idNumber
                     && m.IsActive
                     && (excluding == null || m.Id != excluding),
                cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Finds the serving member holding a single-occupant position, if there is one.
        /// </summary>
        /// <param name="councilId">The council.</param>
        /// <param name="position">The position asked about.</param>
        /// <param name="excluding">A membership to disregard.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The holder, or null when the position is open or admits several.</returns>
        /// <remarks>
        /// Requirement 20. A suspended member still holds their seat, so they still block it:
        /// a council with a suspended secretary has a secretary, and appointing a second one
        /// is how a suspension quietly becomes a removal.
        /// </remarks>
        private async Task<TraditionalCouncilMembers> FindPositionHolderAsync(
            Guid councilId,
            eTraditionalCouncilMemberPosition position,
            Guid? excluding,
            CancellationToken cancellationToken)
        {
            if (!position.IsSingleOccupant())
            {
                return null;
            }

            return await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                m => m.TraditionalCouncilId == councilId
                     && m.Position == position
                     && m.IsActive
                     && (excluding == null || m.Id != excluding),
                cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Generates a free membership reference.
        /// </summary>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The reference, or a failure when none could be generated.</returns>
        /// <remarks>
        /// <para>
        /// The same approach as the council's reference number, and for the same reason: the
        /// unique index is the backstop, so if two registrations generate the same reference
        /// the second save is refused rather than quietly duplicating it.
        /// </para>
        /// <para>
        /// <b>Council filtering is suppressed for the whole of this, and it has to be.</b> The
        /// unique index is <c>(TenantId, MembershipReference)</c> — the reference is unique per
        /// tenant, and a tenant holds many councils. Once Phase H confined a clerk to their own
        /// council, both the count and the collision check below could only see that council,
        /// so a clerk whose council held one member generated TCM-00002 while another council
        /// in the same tenant already had it, all 25 candidates looked free, and the save was
        /// refused by the index as "an unexpected error". That is ordinary registration failing
        /// outright, and it was found by driving the screen rather than by any test: a test
        /// would have had to arrange two councils whose reference numbers overlap, which is
        /// precisely the case nobody thinks to arrange.
        /// </para>
        /// <para>
        /// The <i>tenant</i> filter is deliberately left in place, because the tenant is the
        /// uniqueness domain. This is the first concrete reason the two suppressions had to be
        /// separate things rather than one shared flag.
        /// </para>
        /// </remarks>
        private async Task<(ValidationResponse Response, string Value)> ResolveReferenceAsync(
            CancellationToken cancellationToken)
        {
            var suppression = _councilContext?.SuppressFilter();

            try
            {
                var existing = await _context.CouncilMembers.CountAsync<TraditionalCouncilMembers>(
                    cancellationToken: cancellationToken);

                for (var attempt = 1; attempt <= 25; attempt++)
                {
                    var candidate = $"{ReferencePrefix}-{existing + attempt:00000}";

                    var taken = await _context.CouncilMembers.DoesEntityExistAsync<TraditionalCouncilMembers>(
                        m => m.MembershipReference == candidate, cancellationToken);

                    if (!taken)
                    {
                        return (null, candidate);
                    }
                }
            }
            finally
            {
                suppression?.Dispose();
            }

            _logger.LogError("Could not generate a free membership reference after 25 attempts.");

            return (new ValidationResponse("Could not generate a membership reference. Please try again."), null);
        }

        /// <summary>Appends one entry to a membership's history.</summary>
        /// <param name="memberId">The membership.</param>
        /// <param name="type">What changed.</param>
        /// <param name="previous">The value before.</param>
        /// <param name="next">The value after.</param>
        /// <param name="reason">Why it changed.</param>
        /// <param name="authority">On whose authority.</param>
        /// <param name="effectiveOn">When it took effect.</param>
        /// <param name="label">A short label for the entry.</param>
        /// <param name="actor">The acting user.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <remarks>
        /// Deliberately does not save. Every caller changes the membership and appends its
        /// history, and those two have to land together or neither: a history entry with no
        /// change, or a change with no history, is worse than either on its own.
        /// </remarks>
        private async Task AppendChangeAsync(
            Guid memberId,
            eCouncilMembershipChangeType type,
            string previous,
            string next,
            string reason,
            string authority,
            DateTime effectiveOn,
            string label,
            string actor,
            CancellationToken cancellationToken)
        {
            await _context.CouncilMembershipChange.CreateEntityAsync(
                new CouncilMembershipChange
                {
                    Id = Guid.NewGuid(),
                    TraditionalCouncilMemberId = memberId,
                    ChangeType = type,
                    PreviousValue = previous,
                    NewValue = next,
                    Reason = reason,
                    Authority = authority,
                    EffectiveOn = effectiveOn,
                    Name = label,
                    CreatedBy = actor,
                    ModifiedBy = actor,
                },
                cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Keeps <see cref="CouncilMemberPosition"/> in step with the member's substantive seat.
        /// </summary>
        /// <param name="member">The membership, whose <c>Position</c> is already set.</param>
        /// <param name="actor">The acting user.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <param name="effectiveOn">When the seat was taken. Defaults to the appointment date.</param>
        /// <remarks>
        /// <para>
        /// Phase C added configurable positions and the additional and acting positions a
        /// member may hold (requirements 9, 19, 39, 40). Single occupancy, though, is
        /// guaranteed by a filtered unique index over the membership's own <c>Position</c>
        /// column, and a filtered index cannot read another table - so the rule can only be
        /// enforced against rows that carry the flag themselves. The substantive seat is
        /// therefore mirrored into a holding row, which is what lets an additional or acting
        /// appointment be checked against it in one place.
        /// </para>
        /// <para>
        /// Deliberately does not save, for the same reason <see cref="AppendChangeAsync"/>
        /// does not: the column and the mirror have to land together or neither. A position
        /// added after deployment has no enum member and so has no mirror to write; such a
        /// position is held as an additional one, which is exactly why the configurable table
        /// carries a legacy ordinal.
        /// </para>
        /// </remarks>
        private async Task MirrorSubstantiveAsync(
            TraditionalCouncilMembers member,
            string actor,
            CancellationToken cancellationToken,
            DateTime? effectiveOn = null)
        {
            var ordinal = (int)member.Position;

            var position = await _context.CouncilPosition.GetEntityAsync<CouncilPosition>(
                p => p.LegacyOrdinal == ordinal, cancellationToken: cancellationToken);

            var held = (effectiveOn ?? member.AppointmentDate).Date;
            var timestamp = DateTime.UtcNow;

            var open = await _context.CouncilMemberPosition.GetAllAsync<CouncilMemberPosition>(
                filter: h => h.TraditionalCouncilMemberId == member.Id
                    && h.IsSubstantive
                    && h.IsActive
                    && h.HeldUntil == null,
                asNoTracking: false,
                cancellationToken: cancellationToken);

            // The index allows only one open substantive holding, but checking before closing
            // anything means a re-run of the same seat leaves the record untouched rather than
            // ending the holding and opening an identical one a moment later.
            if (position != null && open.Any(h => h.CouncilPositionId == position.Id))
            {
                return;
            }

            foreach (var previous in open)
            {
                previous.HeldUntil = held;
                previous.EndReason = position == null
                    ? "Moved to a position that is not one of the standard ones."
                    : $"Moved to {position.Name}.";
                previous.ModifiedBy = actor;
                previous.ModifiedOn = timestamp;

                await _context.CouncilMemberPosition.UpdateEntityAsync(
                    previous, cancellationToken: cancellationToken);
            }

            if (position == null)
            {
                _logger.LogWarning(
                    "No configurable position carries the ordinal {Ordinal}, so the substantive " +
                    "seat of member {MemberId} was not mirrored.",
                    ordinal, member.Id);

                return;
            }

            await _context.CouncilMemberPosition.CreateEntityAsync(
                new CouncilMemberPosition
                {
                    Id = Guid.NewGuid(),
                    TraditionalCouncilMemberId = member.Id,
                    CouncilPositionId = position.Id,
                    TraditionalCouncilId = member.TraditionalCouncilId,
                    IsSingleOccupant = position.IsSingleOccupant,
                    IsSubstantive = true,
                    IsActing = false,
                    HeldFrom = held,
                    Name = position.Name,
                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                },
                cancellationToken: cancellationToken);
        }

        /// <summary>Closes every position a member still holds.</summary>
        /// <param name="memberId">The membership.</param>
        /// <param name="endedOn">The date the holdings end.</param>
        /// <param name="reason">Why they ended.</param>
        /// <param name="actor">The acting user.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <remarks>
        /// <para>
        /// Deliberately does not save, for the same reason as its neighbours. This is the
        /// council-member twin of the headman jurisdiction release: when somebody stops
        /// serving, what they held has to be let go in the same breath, or the register shows
        /// a departed member still occupying a seat.
        /// </para>
        /// <para>
        /// A holding whose end date falls <i>after</i> the departure is brought forward rather
        /// than left alone. An acting appointment carries an end date by design (requirement
        /// 39), so a filter on <c>HeldUntil IS NULL</c> alone would walk straight past it and
        /// leave a resigned member acting in a position for months afterwards.
        /// </para>
        /// </remarks>
        private async Task ReleasePositionsAsync(
            Guid memberId,
            DateTime endedOn,
            string reason,
            string actor,
            CancellationToken cancellationToken)
        {
            var holdings = await _context.CouncilMemberPosition.GetAllAsync<CouncilMemberPosition>(
                filter: h => h.TraditionalCouncilMemberId == memberId
                    && h.IsActive
                    && (h.HeldUntil == null || h.HeldUntil > endedOn),
                asNoTracking: false,
                cancellationToken: cancellationToken);

            var timestamp = DateTime.UtcNow;

            foreach (var holding in holdings)
            {
                holding.HeldUntil = endedOn;
                holding.EndReason = reason;
                holding.ModifiedBy = actor;
                holding.ModifiedOn = timestamp;

                await _context.CouncilMemberPosition.UpdateEntityAsync(
                    holding, cancellationToken: cancellationToken);
            }
        }

        /// <summary>
        /// Closes every committee seat a membership still holds.
        /// </summary>
        /// <param name="memberId">The membership that has ended.</param>
        /// <param name="endedOn">The date it ended.</param>
        /// <param name="reason">Why, written onto each seat.</param>
        /// <param name="actor">The acting user, for the audit columns.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <remarks>
        /// <para>
        /// Phase F's counterpart to <see cref="ReleasePositionsAsync"/>, and here rather than
        /// on the committee service for the reason that method is here: it has to run inside
        /// this method's own <c>SaveChangesAsync</c>, so that a membership never ends without
        /// its seats ending with it. A call out to the committee service would save
        /// separately, and a failure between the two would leave a departed member sitting on
        /// committees with no record of why.
        /// </para>
        /// <para>
        /// A seat that began after the closing date is closed on its own start date instead,
        /// so the dates never say a member left before they joined.
        /// </para>
        /// </remarks>
        private async Task ReleaseCommitteeSeatsAsync(
            Guid memberId,
            DateTime endedOn,
            string reason,
            string actor,
            CancellationToken cancellationToken)
        {
            var seats = await _context.CouncilCommitteeMember.GetAllAsync<CouncilCommitteeMember>(
                filter: s => s.TraditionalCouncilMemberId == memberId
                    && s.IsActive
                    && s.ServedUntil == null,
                asNoTracking: false,
                cancellationToken: cancellationToken);

            var timestamp = DateTime.UtcNow;

            foreach (var seat in seats)
            {
                seat.ServedUntil = endedOn < seat.ServedFrom.Date ? seat.ServedFrom.Date : endedOn;
                seat.EndReason = reason;
                seat.ModifiedBy = actor;
                seat.ModifiedOn = timestamp;

                await _context.CouncilCommitteeMember.UpdateEntityAsync(
                    seat, cancellationToken: cancellationToken);
            }
        }

        /// <summary>
        /// Withdraws every permission the membership earned, and marks them as the
        /// membership's doing so that reinstatement can give exactly those back.
        /// </summary>
        /// <param name="memberId">The membership whose standing has changed.</param>
        /// <param name="actor">The acting user, for the audit columns.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>How many grants were withdrawn.</returns>
        /// <remarks>
        /// <para>
        /// Requirement 52. Here rather than on the permissions service for the reason
        /// <see cref="ReleaseCommitteeSeatsAsync"/> is here: it must run inside this method's
        /// own <c>SaveChangesAsync</c>, so that a membership never ends or is suspended
        /// without its permissions going with it. A call out to
        /// <c>IUserRoleService.SetMembershipGrantsAsync</c> would save separately, and a
        /// failure between the two saves would leave a removed member still able to act for
        /// the council - the exact state this exists to prevent.
        /// </para>
        /// <para>
        /// Only grants tagged with this membership are touched. Whatever the account holds in
        /// its own right is the account's, and losing a seat is not a reason to take away a
        /// person's other access.
        /// </para>
        /// </remarks>
        private async Task<int> WithdrawMembershipGrantsAsync(
            Guid memberId,
            string actor,
            CancellationToken cancellationToken)
        {
            var grants = await _context.UserRole.GetAllAsync<UserRole>(
                filter: g => g.TraditionalCouncilMemberId == memberId && g.IsActive,
                asNoTracking: false,
                cancellationToken: cancellationToken);

            if (grants == null || grants.Count == 0)
            {
                return 0;
            }

            var timestamp = DateTime.UtcNow;

            foreach (var grant in grants)
            {
                grant.IsActive = false;
                grant.WithdrawnWithMembership = true;
                grant.ModifiedBy = actor;
                grant.ModifiedOn = timestamp;

                await _context.UserRole.UpdateEntityAsync(
                    grant, cancellationToken: cancellationToken);
            }

            return grants.Count;
        }

        /// <summary>
        /// Gives back the permissions a suspension took away, and only those.
        /// </summary>
        /// <param name="memberId">The membership being reinstated.</param>
        /// <param name="actor">The acting user, for the audit columns.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>How many grants were restored.</returns>
        /// <remarks>
        /// <para>
        /// Requirement 52's other half, with requirement 48. A grant is restored only if it
        /// carries <see cref="UserRole.WithdrawnWithMembership"/> - a role an administrator
        /// deliberately took away stays taken away, because a lifted suspension is not a
        /// reason to overturn somebody's decision.
        /// </para>
        /// <para>
        /// A role the account has acquired in the meantime is skipped rather than restored.
        /// The filtered unique index allows one live grant of a role per account, so
        /// restoring it would fail the whole reinstatement over an access the person already
        /// has.
        /// </para>
        /// </remarks>
        private async Task<int> RestoreMembershipGrantsAsync(
            Guid memberId,
            string actor,
            CancellationToken cancellationToken)
        {
            var withdrawn = await _context.UserRole.GetAllAsync<UserRole>(
                filter: g => g.TraditionalCouncilMemberId == memberId
                    && !g.IsActive
                    && g.WithdrawnWithMembership,
                asNoTracking: false,
                cancellationToken: cancellationToken);

            if (withdrawn == null || withdrawn.Count == 0)
            {
                return 0;
            }

            var accountIds = withdrawn.Select(g => g.UserId).Distinct().ToList();

            var live = (await _context.UserRole.GetAllAsync<UserRole>(
                filter: g => accountIds.Contains(g.UserId) && g.IsActive,
                cancellationToken: cancellationToken))
                .Select(g => (g.UserId, g.RoleId))
                .ToHashSet();

            var timestamp = DateTime.UtcNow;
            var restored = 0;

            foreach (var grant in withdrawn)
            {
                if (live.Contains((grant.UserId, grant.RoleId)))
                {
                    // Already held. The flag is cleared so that it is no longer waiting to be
                    // restored by some later reinstatement.
                    grant.WithdrawnWithMembership = false;
                }
                else
                {
                    grant.IsActive = true;
                    grant.WithdrawnWithMembership = false;
                    restored++;
                }

                grant.ModifiedBy = actor;
                grant.ModifiedOn = timestamp;

                await _context.UserRole.UpdateEntityAsync(
                    grant, cancellationToken: cancellationToken);
            }

            return restored;
        }

        /// <summary>Builds the contact details of a member who is not a registered resident.</summary>
        /// <param name="model">The posted membership.</param>
        /// <param name="actor">The acting user.</param>
        /// <returns>The contact details, or null when none were captured.</returns>
        private static ContactDetails BuildContactDetails(
            TraditionalCouncilMemberViewModel model, string actor)
        {
            if (Trimmed(model.ContactNumber) == null && Trimmed(model.Email) == null)
            {
                return null;
            }

            return new ContactDetails
            {
                Id = Guid.NewGuid(),
                PrimaryCellphoneNumber = Trimmed(model.ContactNumber),
                Email = Trimmed(model.Email),
            };
        }

        /// <summary>Builds the residential address of a member who is not a registered resident.</summary>
        /// <param name="model">The posted membership.</param>
        /// <param name="actor">The acting user.</param>
        /// <returns>The address, or null when none was captured.</returns>
        private static Address BuildAddress(TraditionalCouncilMemberViewModel model, string actor)
        {
            if (Trimmed(model.StreetLine) == null && model.Province == null)
            {
                return null;
            }

            return new Address
            {
                Id = Guid.NewGuid(),
                StreetLine = Trimmed(model.StreetLine),
                city = Trimmed(model.City),
                Province = model.Province ?? default,
                PostalCode = model.PostalCode ?? 0,
                AddressType = eAddressType.Residential,
                CreatedBy = actor,
                ModifiedBy = actor,
                IsActive = true,
            };
        }

        /// <summary>Applies corrected contact details to a membership.</summary>
        /// <param name="member">The membership being corrected.</param>
        /// <param name="model">The corrected details.</param>
        /// <param name="actor">The acting user.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <remarks>
        /// A membership that had no contact details and is now given some needs the new row
        /// <i>added</i>, not hung off the navigation and left to the update. The repository's
        /// update marks the whole graph as modified, so an unsaved child becomes an UPDATE
        /// against a row that does not exist - which fails as a concurrency conflict with
        /// nothing to say it was really a missed insert.
        /// </remarks>
        private async Task ApplyContactDetailsAsync(
            TraditionalCouncilMembers member,
            TraditionalCouncilMemberViewModel model,
            string actor,
            CancellationToken cancellationToken)
        {
            if (member.ContactDetails == null)
            {
                var contact = BuildContactDetails(model, actor);

                if (contact != null)
                {
                    await _context.CouncilMembers.CreateEntityAsync(contact, cancellationToken: cancellationToken);
                    member.ContactDetails = contact;
                }

                return;
            }

            member.ContactDetails.PrimaryCellphoneNumber = Trimmed(model.ContactNumber);
            member.ContactDetails.Email = Trimmed(model.Email);
        }

        /// <summary>Applies a corrected residential address to a membership.</summary>
        /// <param name="member">The membership being corrected.</param>
        /// <param name="model">The corrected details.</param>
        /// <param name="actor">The acting user.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        private async Task ApplyAddressAsync(
            TraditionalCouncilMembers member,
            TraditionalCouncilMemberViewModel model,
            string actor,
            CancellationToken cancellationToken)
        {
            if (member.Address == null)
            {
                var address = BuildAddress(model, actor);

                if (address != null)
                {
                    await _context.CouncilMembers.CreateEntityAsync(address, cancellationToken: cancellationToken);
                    member.Address = address;
                }

                return;
            }

            member.Address.StreetLine = Trimmed(model.StreetLine);
            member.Address.city = Trimmed(model.City);
            member.Address.Province = model.Province ?? member.Address.Province;
            member.Address.PostalCode = model.PostalCode ?? member.Address.PostalCode;
            member.Address.ModifiedBy = actor;
            member.Address.ModifiedOn = DateTime.UtcNow;
        }

        /// <summary>Builds the view of a membership.</summary>
        /// <param name="member">The membership.</param>
        /// <returns>The view model.</returns>
        private static TraditionalCouncilMemberViewModel ToViewModel(TraditionalCouncilMembers member)
            => new()
            {
                Id = member.Id,
                TraditionalCouncilId = member.TraditionalCouncilId,
                TraditionalCouncilName = member.TraditionalCouncil?.Name,
                CommunityMemberId = member.CommunityMemberId,
                IsRegisteredResident = member.CommunityMemberId != null,
                Name = member.Name,
                MembershipReference = member.MembershipReference,
                FullName = member.CommunityMember?.FullName
                           ?? member.Chief?.FullName
                           ?? member.Headsman?.FullName
                           ?? member.FullName,
                LastName = member.CommunityMember?.LastName
                           ?? member.Chief?.LastName
                           ?? member.Headsman?.LastName
                           ?? member.LastName,
                IDNumber = member.IDNumber,
                DisplayIdNumber = member.CommunityMember?.IDNumber
                                  ?? member.Chief?.IDNumber
                                  ?? member.Headsman?.IDNumber
                                  ?? member.IDNumber,

                // Requirements 7, 25 and 28.
                VillageId = member.VillageId,
                VillageSectionId = member.VillageSectionId,
                WardId = member.WardId,
                TraditionalCouncilOfficeId = member.TraditionalCouncilOfficeId,
                ChiefId = member.ChiefId,
                HeadsmanId = member.HeadsmanId,
                VillageName = member.Village?.Name,
                VillageSectionName = member.VillageSection?.SectionName ?? member.VillageSection?.Name,
                WardName = DescribeWard(member.Ward),
                OfficeName = member.TraditionalCouncilOffice?.Name,
                ResidentialVillageName = member.CommunityMember?.Village?.Name,
                LeaderRole = member.ChiefId != null
                    ? "Senior Traditional Leader"
                    : member.HeadsmanId != null ? "Headman" : null,
                Position = member.Position,
                MembershipStatus = member.MembershipStatus,
                AppointmentDate = member.AppointmentDate,
                TermStart = member.TermStart,
                TermEnd = member.TermEnd,
                HasExpiredTerm = member.TermEnd != null && member.TermEnd < DateTime.UtcNow.Date,
                AppointingAuthority = member.AppointingAuthority,
                AppointmentReference = member.AppointmentReference,
                AppointmentType = member.AppointmentType,
                AppointmentMethod = member.AppointmentMethod,
                Notes = member.Notes,
                ContactNumber = member.CommunityMember?.ContactDetails?.PrimaryCellphoneNumber
                                ?? member.Chief?.ContactNumber
                                ?? member.ContactDetails?.PrimaryCellphoneNumber,
                Email = member.CommunityMember?.ContactDetails?.Email
                        ?? member.Chief?.Email
                        ?? member.ContactDetails?.Email,
                // Requirement 70. The profile used to say "held on the community member's
                // record" where a member is a registered resident, which is true and no use
                // to somebody who opened the profile to find the address. The record is still
                // the resident's - it is read from there, corrected there, and the screen says
                // so - but it is shown.
                StreetLine = member.CommunityMember?.Address?.StreetLine ?? member.Address?.StreetLine,
                City = member.CommunityMember?.Address?.city ?? member.Address?.city,
                Province = member.CommunityMember?.Address?.Province ?? member.Address?.Province,
                PostalCode = member.CommunityMember?.Address?.PostalCode ?? member.Address?.PostalCode,
                IsActive = member.IsActive,
                ModifiedBy = member.ModifiedBy,
                ModifiedOn = member.ModifiedOn,
            };

        /// <summary>
        /// Returns whether a standing ends the membership, as opposed to interrupting it.
        /// </summary>
        /// <param name="status">The standing.</param>
        /// <returns><c>true</c> when the person is no longer a member of the council.</returns>
        /// <remarks>
        /// Suspension is deliberately absent. A suspended member is still a member - that is
        /// what makes requirement 48's reinstatement possible, and what stops their seat being
        /// given away while the matter is being decided.
        /// </remarks>
        private static bool EndsMembership(eAppointmentStatus status)
            => status is eAppointmentStatus.Resigned
                or eAppointmentStatus.Retired
                or eAppointmentStatus.Deceased
                or eAppointmentStatus.Dismissed
                or eAppointmentStatus.TermExpired;

        /// <summary>Describes a term end date for the history, including an open-ended one.</summary>
        /// <param name="date">The date, or null.</param>
        /// <returns>The date as text, or "open-ended".</returns>
        private static string Describe(DateTime? date)
            => date?.ToString("yyyy-MM-dd") ?? "open-ended";

        /// <summary>Returns <paramref name="value"/> trimmed, or null when it holds nothing.</summary>
        /// <param name="value">The value to trim.</param>
        /// <returns>The trimmed value, or null.</returns>
        private static string Trimmed(string value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>Returns <paramref name="value"/>, or null when it is an empty identifier.</summary>
        /// <param name="value">The posted identifier.</param>
        /// <returns>The identifier, or null.</returns>
        /// <remarks>
        /// An unselected dropdown posts the empty GUID rather than nothing at all, and an
        /// empty GUID stored in a foreign key is a row pointing at a village that does not
        /// exist. This is <see cref="Trimmed(string)"/> for identifiers.
        /// </remarks>
        private static Guid? Identifier(Guid? value)
            => value == null || value == Guid.Empty ? null : value;

        /// <summary>Returns a municipal ward in words.</summary>
        /// <param name="ward">The ward, or null.</param>
        /// <returns>The ward for display, or null when there is none.</returns>
        /// <remarks>
        /// A ward has no name of its own - it is a number inside a municipality, which is why
        /// <c>Ward</c> carries <c>Number</c> and no <c>Name</c>. "Ward 7" on its own is
        /// ambiguous across municipalities, so the municipality is named with it wherever it
        /// has been loaded.
        /// </remarks>
        private static string DescribeWard(Ward ward)
        {
            if (ward == null)
            {
                return null;
            }

            return ward.Municipality?.Name == null
                ? $"Ward {ward.Number}"
                : $"Ward {ward.Number}, {ward.Municipality.Name}";
        }

        /// <summary>Returns the acting user for the audit columns.</summary>
        /// <returns>The user's name, or the system actor when the request has none.</returns>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
