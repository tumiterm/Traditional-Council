// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the Council Position Service

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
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
    /// Maintains the council positions, who holds them, and what they carry.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 Phase C. The positions used to be an enum, which meant a council could not
    /// add one without a deployment (requirement 9), a position could carry no
    /// responsibilities of its own (requirement 24), and a member could hold exactly one
    /// position because it was a column (requirements 19, 39, 40).
    /// </para>
    /// <para>
    /// The member's own <c>Position</c> column stays authoritative for their substantive seat,
    /// and the filtered unique index over it still enforces requirement 20. Every substantive
    /// seat is mirrored into <see cref="CouncilMemberPosition"/> so additional and acting
    /// holdings are checked against substantive ones in one place; this service never writes
    /// that mirror on its own, because the column and the mirror have to move together and
    /// the membership service owns the column.
    /// </para>
    /// </remarks>
    public class CouncilPositionService : ICouncilPositionService
    {
        #region Fields

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";

        private readonly IUnitOfWork _context;
        private readonly ILogger<CouncilPositionService> _logger;
        private readonly ICurrentUserContext _currentUser;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncilPositionService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="currentUser">Supplies the acting user for the audit columns.</param>
        public CouncilPositionService(
            IUnitOfWork context,
            ILogger<CouncilPositionService> logger,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        #region Positions

        /// <inheritdoc />
        public async Task<IEnumerable<CouncilPositionViewModel>> GetPositionsAsync(
            bool includeRetired = false, CancellationToken cancellationToken = default)
        {
            var positions = await _context.CouncilPosition.GetAllAsync<CouncilPosition>(
                filter: p => includeRetired || p.IsActive,
                includes: "Responsibilities",
                cancellationToken: cancellationToken);

            var ids = positions.Select(p => p.Id).ToList();

            var holdings = await _context.CouncilMemberPosition.GetAllAsync<CouncilMemberPosition>(
                filter: h => ids.Contains(h.CouncilPositionId)
                    && h.IsActive
                    && h.HeldUntil == null,
                cancellationToken: cancellationToken);

            var counts = holdings
                .GroupBy(h => h.CouncilPositionId)
                .ToDictionary(g => g.Key, g => g.Count());

            return positions
                .OrderBy(p => p.DisplayOrder)
                .ThenBy(p => p.Name)
                .Select(p => new CouncilPositionViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    IsSingleOccupant = p.IsSingleOccupant,
                    DisplayOrder = p.DisplayOrder,
                    IsActive = p.IsActive,
                    IsSystem = p.IsSystem,
                    CurrentHolders = counts.TryGetValue(p.Id, out var held) ? held : 0,
                    Responsibilities = (p.Responsibilities ?? new List<CouncilResponsibility>())
                        .Where(r => r.IsActive)
                        .OrderBy(r => r.EndedOn != null)
                        .ThenBy(r => r.AssignedOn)
                        .Select(r => ToViewModel(r, "Position"))
                        .ToList(),
                })
                .ToList();
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> SavePositionAsync(
            CouncilPositionViewModel model, CancellationToken cancellationToken = default)
        {
            if (model == null)
            {
                return new ValidationResponse("No position details were supplied.");
            }

            var name = Trimmed(model.Name);

            if (name == null)
            {
                return new ValidationResponse("A position needs a name.");
            }

            if (name.Length > 120)
            {
                return new ValidationResponse("A position's name cannot be longer than 120 characters.");
            }

            if (model.DisplayOrder < 0 || model.DisplayOrder > 999)
            {
                return new ValidationResponse("The display order must be between 0 and 999.");
            }

            try
            {
                var clash = await _context.CouncilPosition.GetEntityAsync<CouncilPosition>(
                    p => p.Name == name && p.Id != model.Id, cancellationToken: cancellationToken);

                if (clash != null)
                {
                    return new ValidationResponse($"A position called {name} already exists.");
                }

                var actor = GetActor();

                if (model.Id == Guid.Empty)
                {
                    await _context.CouncilPosition.CreateEntityAsync(
                        new CouncilPosition
                        {
                            Id = Guid.NewGuid(),
                            Name = name,
                            IsSingleOccupant = model.IsSingleOccupant,
                            DisplayOrder = model.DisplayOrder,
                            IsActive = model.IsActive,
                            IsSystem = false,
                            CreatedBy = actor,
                            ModifiedBy = actor,
                        },
                        cancellationToken: cancellationToken);

                    await _context.SaveChangesAsync(cancellationToken);

                    _logger.LogInformation("Council position {Name} added by {Actor}.", name, actor);

                    return new ValidationResponse();
                }

                var position = await _context.CouncilPosition.GetEntityAsync<CouncilPosition>(
                    p => p.Id == model.Id, asNoTracking: false, cancellationToken: cancellationToken);

                if (position == null)
                {
                    return new ValidationResponse("The position was not found.");
                }

                // A seeded position is referred to by stored memberships through its legacy
                // ordinal, so its name and its occupancy rule are not ours to rewrite - only
                // its ordering and whether it is still offered.
                if (position.IsSystem && (position.Name != name
                    || position.IsSingleOccupant != model.IsSingleOccupant))
                {
                    return new ValidationResponse(
                        $"{position.Name} is one of the standard council positions. Its name and " +
                        "occupancy rule cannot be changed, but it can be reordered or taken out of use.");
                }

                var open = await GetOpenHoldingsAsync(position.Id, cancellationToken);

                // Requirement 20 is enforced by a filtered unique index that reads this flag
                // off the holding rows. Turning it on while two people hold the position would
                // leave the database unable to accept the change, so it is refused here with an
                // explanation rather than thrown back as an index violation.
                if (model.IsSingleOccupant && !position.IsSingleOccupant)
                {
                    var substantiveOrPlain = open.Where(h => !h.IsActing).ToList();

                    if (substantiveOrPlain.Count > 1)
                    {
                        return new ValidationResponse(
                            $"{position.Name} is currently held by {substantiveOrPlain.Count} members, " +
                            "so it cannot be limited to one. End the other holdings first.");
                    }
                }

                position.Name = name;
                position.IsSingleOccupant = model.IsSingleOccupant;
                position.DisplayOrder = model.DisplayOrder;
                position.IsActive = model.IsActive;
                position.ModifiedBy = actor;
                position.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilPosition.UpdateEntityAsync(
                    position, cancellationToken: cancellationToken);

                // The flag is denormalised onto every open holding for the index to read. It
                // has to reach all of them in the same save, or the two would disagree and the
                // guarantee would quietly weaken.
                foreach (var holding in open.Where(h => h.IsSingleOccupant != model.IsSingleOccupant))
                {
                    holding.IsSingleOccupant = model.IsSingleOccupant;
                    holding.ModifiedBy = actor;
                    holding.ModifiedOn = DateTime.UtcNow;

                    await _context.CouncilMemberPosition.UpdateEntityAsync(
                        holding, cancellationToken: cancellationToken);
                }

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation("Council position {Name} changed by {Actor}.", name, actor);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save council position {PositionId}.", model.Id);
                return new ValidationResponse("An unexpected error occurred while saving the position.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> SetPositionAvailabilityAsync(
            Guid id, bool available, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("A position must be identified.");
            }

            try
            {
                var position = await _context.CouncilPosition.GetEntityAsync<CouncilPosition>(
                    p => p.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (position == null)
                {
                    return new ValidationResponse("The position was not found.");
                }

                if (position.IsActive == available)
                {
                    return new ValidationResponse(available
                        ? $"{position.Name} is already available for appointment."
                        : $"{position.Name} is already out of use.");
                }

                if (!available)
                {
                    var open = await GetOpenHoldingsAsync(id, cancellationToken);

                    // Taking a position out of use is about what may be appointed to next. It
                    // says nothing about whoever holds it now, and quietly ending their holding
                    // would be a removal nobody recorded.
                    if (open.Count > 0)
                    {
                        return new ValidationResponse(
                            $"{position.Name} is still held by {open.Count} " +
                            (open.Count == 1 ? "member" : "members") +
                            ". End those holdings before taking the position out of use.");
                    }
                }

                var actor = GetActor();

                position.IsActive = available;
                position.ModifiedBy = actor;
                position.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilPosition.UpdateEntityAsync(
                    position, cancellationToken: cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Council position {Name} {State} by {Actor}.",
                    position.Name, available ? "made available" : "taken out of use", actor);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to change the availability of position {PositionId}.", id);
                return new ValidationResponse(
                    "An unexpected error occurred while changing the position's availability.");
            }
        }

        #endregion

        #region Holdings

        /// <inheritdoc />
        public async Task<ValidationResponse> AssignPositionAsync(
            Guid memberId,
            Guid positionId,
            bool isActing,
            DateTime? heldFrom = null,
            DateTime? heldUntil = null,
            CancellationToken cancellationToken = default)
        {
            if (memberId == Guid.Empty)
            {
                return new ValidationResponse("A council member must be identified.");
            }

            if (positionId == Guid.Empty)
            {
                return new ValidationResponse("A position must be selected.");
            }

            var from = (heldFrom ?? DateTime.UtcNow).Date;
            var until = heldUntil?.Date;

            if (until != null && until < from)
            {
                return new ValidationResponse("The end date cannot fall before the start date.");
            }

            // Requirement 39. Acting without an end date is not acting, it is holding the
            // position, and the whole value of the distinction is that it has a limit.
            if (isActing && until == null)
            {
                return new ValidationResponse("An acting appointment needs an end date.");
            }

            try
            {
                var member = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                    m => m.Id == memberId, cancellationToken: cancellationToken);

                if (member == null)
                {
                    return new ValidationResponse("Council member not found.");
                }

                if (!member.IsActive)
                {
                    return new ValidationResponse(
                        $"{member.Name}'s membership has ended, so they cannot take on a position.");
                }

                var position = await _context.CouncilPosition.GetEntityAsync<CouncilPosition>(
                    p => p.Id == positionId, cancellationToken: cancellationToken);

                if (position == null)
                {
                    return new ValidationResponse("The position was not found.");
                }

                if (!position.IsActive)
                {
                    return new ValidationResponse(
                        $"{position.Name} has been taken out of use and cannot be assigned.");
                }

                var existing = await _context.CouncilMemberPosition.GetAllAsync<CouncilMemberPosition>(
                    filter: h => h.TraditionalCouncilMemberId == memberId
                        && h.CouncilPositionId == positionId
                        && h.IsActive
                        && h.HeldUntil == null,
                    cancellationToken: cancellationToken);

                if (existing.Any())
                {
                    return new ValidationResponse($"{member.Name} already holds {position.Name}.");
                }

                // The substantive seat lives on the membership itself, so a position that is
                // already somebody's substantive seat is occupied even though its mirror row
                // and this new one could sit side by side as far as any single index can see.
                if (position.IsSingleOccupant && !isActing)
                {
                    var occupant = await FindOccupantAsync(
                        member.TraditionalCouncilId, position, memberId, cancellationToken);

                    if (occupant != null)
                    {
                        return new ValidationResponse(
                            $"{position.Name} is already held by {occupant}. " +
                            "End that holding first, or record this as an acting appointment.");
                    }
                }

                var actor = GetActor();

                await _context.CouncilMemberPosition.CreateEntityAsync(
                    new CouncilMemberPosition
                    {
                        Id = Guid.NewGuid(),
                        TraditionalCouncilMemberId = memberId,
                        CouncilPositionId = positionId,
                        TraditionalCouncilId = member.TraditionalCouncilId,
                        IsSingleOccupant = position.IsSingleOccupant,
                        IsSubstantive = false,
                        IsActing = isActing,
                        HeldFrom = from,
                        HeldUntil = until,
                        Name = isActing
                            ? $"Acting {position.Name}"
                            : position.Name,
                        CreatedBy = actor,
                        ModifiedBy = actor,
                    },
                    cancellationToken: cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "{Member} given {Position}{Acting} by {Actor}.",
                    member.Name, position.Name, isActing ? " (acting)" : string.Empty, actor);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to assign position {PositionId} to member {MemberId}.", positionId, memberId);
                return new ValidationResponse("An unexpected error occurred while assigning the position.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> EndHoldingAsync(
            Guid holdingId,
            string reason,
            DateTime? endedOn = null,
            CancellationToken cancellationToken = default)
        {
            if (holdingId == Guid.Empty)
            {
                return new ValidationResponse("A position holding must be identified.");
            }

            try
            {
                var holding = await _context.CouncilMemberPosition.GetEntityAsync<CouncilMemberPosition>(
                    h => h.Id == holdingId, asNoTracking: false, cancellationToken: cancellationToken);

                if (holding == null)
                {
                    return new ValidationResponse("The position holding was not found.");
                }

                // The substantive seat is a mirror of the membership's own column. Ending it
                // here would leave the member showing a position they no longer hold, so it
                // goes through a change of position instead.
                if (holding.IsSubstantive)
                {
                    return new ValidationResponse(
                        "This is the member's substantive position. Change their position on the " +
                        "membership instead, so the change is recorded in their history.");
                }

                if (holding.HeldUntil != null && holding.HeldUntil.Value.Date <= DateTime.UtcNow.Date)
                {
                    return new ValidationResponse("That position holding has already ended.");
                }

                var ended = (endedOn ?? DateTime.UtcNow).Date;

                if (ended < holding.HeldFrom.Date)
                {
                    return new ValidationResponse(
                        "The end date cannot fall before the date the position was taken.");
                }

                var actor = GetActor();

                holding.HeldUntil = ended;
                holding.EndReason = Trimmed(reason);
                holding.ModifiedBy = actor;
                holding.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilMemberPosition.UpdateEntityAsync(
                    holding, cancellationToken: cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                _logger.LogInformation(
                    "Position holding {HoldingId} ended on {Ended} by {Actor}.", holdingId, ended, actor);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to end position holding {HoldingId}.", holdingId);
                return new ValidationResponse("An unexpected error occurred while ending the position.");
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<CouncilMemberPositionViewModel>> GetLapsedActingAsync(
            Guid? councilId = null, CancellationToken cancellationToken = default)
        {
            var today = DateTime.UtcNow.Date;

            var holdings = await _context.CouncilMemberPosition.GetAllAsync<CouncilMemberPosition>(
                filter: h => h.IsActive
                    && h.IsActing
                    && h.HeldUntil != null
                    && h.HeldUntil < today
                    && (councilId == null || h.TraditionalCouncilId == councilId),
                includes: "CouncilPosition,TraditionalCouncilMember",
                cancellationToken: cancellationToken);

            return holdings
                .OrderBy(h => h.HeldUntil)
                .Select(ToViewModel)
                .ToList();
        }

        #endregion

        #region Responsibilities

        /// <inheritdoc />
        public async Task<ValidationResponse> SaveResponsibilityAsync(
            CouncilResponsibilityViewModel model,
            Guid? positionId,
            Guid? memberId,
            CancellationToken cancellationToken = default)
        {
            if (model == null)
            {
                return new ValidationResponse("No responsibility details were supplied.");
            }

            var description = Trimmed(model.Description);

            if (description == null)
            {
                return new ValidationResponse("Describe the responsibility.");
            }

            if (description.Length > 300)
            {
                return new ValidationResponse(
                    "A responsibility's description cannot be longer than 300 characters.");
            }

            var detail = Trimmed(model.Detail);

            if (detail != null && detail.Length > 1000)
            {
                return new ValidationResponse("The detail cannot be longer than 1000 characters.");
            }

            var hasPosition = positionId != null && positionId != Guid.Empty;
            var hasMember = memberId != null && memberId != Guid.Empty;

            if (hasPosition == hasMember)
            {
                return new ValidationResponse(
                    "A responsibility belongs either to a position or to a member, not to both " +
                    "and not to neither.");
            }

            try
            {
                if (hasPosition && !await _context.CouncilPosition.DoesEntityExistAsync<CouncilPosition>(
                    p => p.Id == positionId, cancellationToken))
                {
                    return new ValidationResponse("The position was not found.");
                }

                if (hasMember && !await _context.CouncilMembers.DoesEntityExistAsync<TraditionalCouncilMembers>(
                    m => m.Id == memberId, cancellationToken))
                {
                    return new ValidationResponse("Council member not found.");
                }

                var actor = GetActor();
                var assigned = (model.AssignedOn == default ? DateTime.UtcNow : model.AssignedOn).Date;

                if (model.Id == Guid.Empty)
                {
                    await _context.CouncilResponsibility.CreateEntityAsync(
                        new CouncilResponsibility
                        {
                            Id = Guid.NewGuid(),
                            CouncilPositionId = hasPosition ? positionId : null,
                            TraditionalCouncilMemberId = hasMember ? memberId : null,
                            Description = description,
                            Detail = detail,
                            AssignedOn = assigned,
                            Name = description.Length > 200 ? description.Substring(0, 200) : description,
                            CreatedBy = actor,
                            ModifiedBy = actor,
                        },
                        cancellationToken: cancellationToken);

                    await _context.SaveChangesAsync(cancellationToken);

                    return new ValidationResponse();
                }

                var responsibility = await _context.CouncilResponsibility
                    .GetEntityAsync<CouncilResponsibility>(
                        r => r.Id == model.Id, asNoTracking: false, cancellationToken: cancellationToken);

                if (responsibility == null)
                {
                    return new ValidationResponse("The responsibility was not found.");
                }

                // Moving a responsibility from one owner to another is not a correction, it is
                // a different responsibility. The check constraint allows only one parent, and
                // reassigning one would rewrite history for whoever held it.
                if (responsibility.CouncilPositionId != (hasPosition ? positionId : null)
                    || responsibility.TraditionalCouncilMemberId != (hasMember ? memberId : null))
                {
                    return new ValidationResponse(
                        "A responsibility cannot be moved to a different position or member. " +
                        "End this one and record a new one.");
                }

                responsibility.Description = description;
                responsibility.Detail = detail;
                responsibility.AssignedOn = assigned;
                responsibility.Name = description.Length > 200
                    ? description.Substring(0, 200)
                    : description;
                responsibility.ModifiedBy = actor;
                responsibility.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilResponsibility.UpdateEntityAsync(
                    responsibility, cancellationToken: cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save responsibility {ResponsibilityId}.", model.Id);
                return new ValidationResponse(
                    "An unexpected error occurred while saving the responsibility.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> EndResponsibilityAsync(
            Guid id, DateTime? endedOn = null, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("A responsibility must be identified.");
            }

            try
            {
                var responsibility = await _context.CouncilResponsibility
                    .GetEntityAsync<CouncilResponsibility>(
                        r => r.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (responsibility == null)
                {
                    return new ValidationResponse("The responsibility was not found.");
                }

                if (responsibility.EndedOn != null)
                {
                    return new ValidationResponse("That responsibility has already ended.");
                }

                var ended = (endedOn ?? DateTime.UtcNow).Date;

                if (ended < responsibility.AssignedOn.Date)
                {
                    return new ValidationResponse(
                        "The end date cannot fall before the date the responsibility was taken on.");
                }

                var actor = GetActor();

                responsibility.EndedOn = ended;
                responsibility.ModifiedBy = actor;
                responsibility.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilResponsibility.UpdateEntityAsync(
                    responsibility, cancellationToken: cancellationToken);

                await _context.SaveChangesAsync(cancellationToken);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to end responsibility {ResponsibilityId}.", id);
                return new ValidationResponse(
                    "An unexpected error occurred while ending the responsibility.");
            }
        }

        /// <inheritdoc />
        public async Task<CouncilMemberResponsibilitiesViewModel> GetMemberResponsibilitiesAsync(
            Guid memberId, CancellationToken cancellationToken = default)
        {
            if (memberId == Guid.Empty)
            {
                return null;
            }

            var member = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                m => m.Id == memberId, cancellationToken: cancellationToken);

            if (member == null)
            {
                return null;
            }

            var holdings = await _context.CouncilMemberPosition.GetAllAsync<CouncilMemberPosition>(
                filter: h => h.TraditionalCouncilMemberId == memberId && h.IsActive,
                includes: "CouncilPosition",
                cancellationToken: cancellationToken);

            var current = holdings
                .Where(h => h.HeldUntil == null || h.HeldUntil.Value.Date >= DateTime.UtcNow.Date)
                .ToList();

            var positionIds = current.Select(h => h.CouncilPositionId).Distinct().ToList();

            // Requirements 18 and 24 as one answer: what comes with the positions the member
            // holds, and what was given to them personally.
            var fromPositions = await _context.CouncilResponsibility
                .GetAllAsync<CouncilResponsibility>(
                    filter: r => r.CouncilPositionId != null
                        && positionIds.Contains(r.CouncilPositionId.Value)
                        && r.IsActive,
                    cancellationToken: cancellationToken);

            var fromMember = await _context.CouncilResponsibility
                .GetAllAsync<CouncilResponsibility>(
                    filter: r => r.TraditionalCouncilMemberId == memberId && r.IsActive,
                    cancellationToken: cancellationToken);

            var responsibilities = fromPositions
                .Select(r => ToViewModel(r, "Position"))
                .Concat(fromMember.Select(r => ToViewModel(r, "Member")))
                .OrderBy(r => !r.IsCurrent)
                .ThenBy(r => r.Source)
                .ThenBy(r => r.AssignedOn)
                .ToList();

            return new CouncilMemberResponsibilitiesViewModel
            {
                TraditionalCouncilMemberId = member.Id,
                MemberName = member.Name,
                Positions = holdings
                    .OrderByDescending(h => h.HeldUntil == null)
                    .ThenByDescending(h => h.IsSubstantive)
                    .ThenByDescending(h => h.HeldFrom)
                    .Select(ToViewModel)
                    .ToList(),
                Responsibilities = responsibilities,
            };
        }

        #endregion

        #region Helpers

        /// <summary>Returns the open holdings of a position, tracked for update.</summary>
        /// <param name="positionId">The position.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The holdings nobody has ended.</returns>
        private async Task<List<CouncilMemberPosition>> GetOpenHoldingsAsync(
            Guid positionId, CancellationToken cancellationToken)
        {
            var holdings = await _context.CouncilMemberPosition.GetAllAsync<CouncilMemberPosition>(
                filter: h => h.CouncilPositionId == positionId
                    && h.IsActive
                    && h.HeldUntil == null,
                asNoTracking: false,
                cancellationToken: cancellationToken);

            return holdings.ToList();
        }

        /// <summary>
        /// Returns the name of whoever already holds a single-occupant position on a council.
        /// </summary>
        /// <param name="councilId">The council.</param>
        /// <param name="position">The position.</param>
        /// <param name="exceptMemberId">The member being assigned, who is not a clash.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The occupant's name, or null when the position is free.</returns>
        /// <remarks>
        /// Two places have to be asked, and that is the point of the mirror. The membership's
        /// own <c>Position</c> column is authoritative for substantive seats and is what the
        /// requirement 20 index covers; the holding rows carry additional and acting
        /// appointments. A filtered unique index cannot read another table, so neither index
        /// can see the other's rows - the service is where the two meet.
        /// </remarks>
        private async Task<string> FindOccupantAsync(
            Guid councilId,
            CouncilPosition position,
            Guid exceptMemberId,
            CancellationToken cancellationToken)
        {
            var holding = await _context.CouncilMemberPosition.GetAllAsync<CouncilMemberPosition>(
                filter: h => h.TraditionalCouncilId == councilId
                    && h.CouncilPositionId == position.Id
                    && h.TraditionalCouncilMemberId != exceptMemberId
                    && h.IsActive
                    && !h.IsActing
                    && h.HeldUntil == null,
                includes: "TraditionalCouncilMember",
                cancellationToken: cancellationToken);

            var held = holding.FirstOrDefault();

            if (held != null)
            {
                return held.TraditionalCouncilMember?.Name ?? "another member";
            }

            // A seeded position also exists as an enum member, and a member's substantive seat
            // is still stored that way. Without this, the standard positions would be
            // enforced only against each other's mirror rows.
            if (position.LegacyOrdinal == null)
            {
                return null;
            }

            var legacy = (eTraditionalCouncilMemberPosition)position.LegacyOrdinal.Value;

            var member = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                m => m.TraditionalCouncilId == councilId
                    && m.Position == legacy
                    && m.Id != exceptMemberId
                    && m.IsActive,
                cancellationToken: cancellationToken);

            return member?.Name;
        }

        /// <summary>Maps a holding onto its view model.</summary>
        /// <param name="holding">The holding.</param>
        /// <returns>The view model.</returns>
        private static CouncilMemberPositionViewModel ToViewModel(CouncilMemberPosition holding)
        {
            var name = holding.CouncilPosition?.Name ?? holding.Name;

            return new CouncilMemberPositionViewModel
            {
                Id = holding.Id,
                TraditionalCouncilMemberId = holding.TraditionalCouncilMemberId,
                MemberName = holding.TraditionalCouncilMember?.Name,
                CouncilPositionId = holding.CouncilPositionId,
                PositionName = name,
                IsSubstantive = holding.IsSubstantive,
                IsActing = holding.IsActing,
                HeldFrom = holding.HeldFrom,
                HeldUntil = holding.HeldUntil,
                EndReason = holding.EndReason,
                What = holding.IsSubstantive
                    ? name
                    : holding.IsActing ? $"Acting {name}" : $"{name} (additional)",
            };
        }

        /// <summary>Maps a responsibility onto its view model.</summary>
        /// <param name="responsibility">The responsibility.</param>
        /// <param name="source">Where it comes from - the position, or the person.</param>
        /// <returns>The view model.</returns>
        private static CouncilResponsibilityViewModel ToViewModel(
            CouncilResponsibility responsibility, string source)
            => new CouncilResponsibilityViewModel
            {
                Id = responsibility.Id,
                Description = responsibility.Description,
                Detail = responsibility.Detail,
                AssignedOn = responsibility.AssignedOn,
                EndedOn = responsibility.EndedOn,
                Source = source,
                CouncilPositionId = responsibility.CouncilPositionId,
                TraditionalCouncilMemberId = responsibility.TraditionalCouncilMemberId,
            };

        /// <summary>Returns <paramref name="value"/> trimmed, or null when it holds nothing.</summary>
        /// <param name="value">The value to trim.</param>
        /// <returns>The trimmed value, or null.</returns>
        private static string Trimmed(string value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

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
