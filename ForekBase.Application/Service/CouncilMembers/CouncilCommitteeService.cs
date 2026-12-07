// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the Council Committee Service

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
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
    /// Maintains a council's committees and subcommittees, and the seats on them.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Module 03 Phase F: requirements 22 and 23, and the committee half of 70. Before this
    /// there was no committee anywhere in the codebase, so a council could record who its
    /// members were and what offices they held, but not that six of them sit on the finance
    /// committee and one of them chairs it.
    /// </para>
    /// <para>
    /// <b>The rules live here, and the two that can be are also in the database.</b> A filtered
    /// unique index can say "not twice"; it cannot say "not that member", "not any more" or
    /// "not that council". So the indexes carry one current holder per single-occupant position
    /// per committee and one current seat per member per committee, and this service carries the
    /// rest - the same division Phase B and Phase C settled on.
    /// </para>
    /// </remarks>
    public class CouncilCommitteeService : ICouncilCommitteeService
    {
        #region Fields

        /// <summary>Audit actor used when no user is attached to the request.</summary>
        private const string SystemActor = "System";

        private readonly IUnitOfWork _context;
        private readonly ILogger<CouncilCommitteeService> _logger;
        private readonly ICurrentUserContext _currentUser;
        private readonly ICouncilContext _councilContext;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncilCommitteeService"/> class.
        /// </summary>
        /// <param name="context">The unit of work for data access and persistence.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="currentUser">Supplies the acting user for the audit columns.</param>
        /// <param name="councilContext">The council a confined user is held to. Phase H.</param>
        public CouncilCommitteeService(
            IUnitOfWork context,
            ILogger<CouncilCommitteeService> logger,
            ICurrentUserContext currentUser,
            ICouncilContext councilContext = null)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
            _councilContext = councilContext;
        }

        #region Committees

        /// <inheritdoc />
        public async Task<IEnumerable<CouncilCommitteeViewModel>> GetCommitteesAsync(
            Guid traditionalCouncilId,
            bool includeDisbanded = false,
            CancellationToken cancellationToken = default)
        {
            if (traditionalCouncilId == Guid.Empty)
            {
                return Enumerable.Empty<CouncilCommitteeViewModel>();
            }

            var committees = (await _context.CouncilCommittee.GetAllAsync<CouncilCommittee>(
                filter: c => c.TraditionalCouncilId == traditionalCouncilId
                    && c.IsActive
                    && (includeDisbanded || c.DisbandedOn == null),
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<CouncilCommittee>();

            if (committees.Count == 0)
            {
                return Enumerable.Empty<CouncilCommitteeViewModel>();
            }

            // The seats, for every committee listed, in one pass - and the list carries them
            // because the screen renders them. It did not, at first: the list query filled a
            // count and left the seats empty, so every committee on the screen read "nobody
            // has been seated on this committee" however many members sat on it. The tests
            // did not see it, because they asked the single-committee read, which does load
            // them. One loader now serves both, which is why that can no longer drift.
            var seats = await GetSeatsAsync(
                committees.Select(c => c.Id).ToList(), cancellationToken);

            var byId = committees.ToDictionary(c => c.Id);

            CouncilCommitteeViewModel Describe(CouncilCommittee c)
            {
                var own = seats.TryGetValue(c.Id, out var list)
                    ? list
                    : new List<CouncilCommitteeSeatViewModel>();

                return new CouncilCommitteeViewModel
                {
                    Id = c.Id,
                    TraditionalCouncilId = c.TraditionalCouncilId,
                    ParentCommitteeId = c.ParentCommitteeId,
                    ParentCommitteeName = c.ParentCommitteeId is Guid parent
                        && byId.TryGetValue(parent, out var p) ? p.Name : null,
                    Name = c.Name,
                    TermsOfReference = c.TermsOfReference,
                    EstablishedOn = c.EstablishedOn,
                    DisbandedOn = c.DisbandedOn,
                    DisbandReason = c.DisbandReason,
                    Seats = own,
                    ServingMembers = own.Count(s => s.IsServing),
                };
            }

            // Parents first, each carrying its own subcommittees, so the screen can render the
            // structure without working out the hierarchy for itself. A subcommittee whose
            // parent is disbanded and therefore filtered out is still listed at the top level
            // rather than dropped: a committee that exists should appear somewhere.
            return committees
                .Where(c => c.ParentCommitteeId == null || !byId.ContainsKey(c.ParentCommitteeId.Value))
                .OrderBy(c => c.Name)
                .Select(c => Describe(c) with
                {
                    Subcommittees = committees
                        .Where(s => s.ParentCommitteeId == c.Id)
                        .OrderBy(s => s.Name)
                        .Select(Describe)
                        .ToList(),
                })
                .ToList();
        }

        /// <inheritdoc />
        public async Task<CouncilCommitteeViewModel> GetCommitteeAsync(
            Guid id, CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            var committee = await _context.CouncilCommittee.GetEntityAsync<CouncilCommittee>(
                c => c.Id == id, cancellationToken: cancellationToken);

            if (committee == null)
            {
                return null;
            }

            var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                c => c.Id == committee.TraditionalCouncilId, cancellationToken: cancellationToken);

            var parent = committee.ParentCommitteeId == null
                ? null
                : await _context.CouncilCommittee.GetEntityAsync<CouncilCommittee>(
                    c => c.Id == committee.ParentCommitteeId.Value, cancellationToken: cancellationToken);

            var subcommittees = (await _context.CouncilCommittee.GetAllAsync<CouncilCommittee>(
                filter: c => c.ParentCommitteeId == id && c.IsActive,
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<CouncilCommittee>();

            var seats = (await GetSeatsAsync(new[] { id }, cancellationToken))
                .TryGetValue(id, out var own)
                ? own
                : new List<CouncilCommitteeSeatViewModel>();

            return new CouncilCommitteeViewModel
            {
                Id = committee.Id,
                TraditionalCouncilId = committee.TraditionalCouncilId,
                TraditionalCouncilName = council?.Name,
                ParentCommitteeId = committee.ParentCommitteeId,
                ParentCommitteeName = parent?.Name,
                Name = committee.Name,
                TermsOfReference = committee.TermsOfReference,
                EstablishedOn = committee.EstablishedOn,
                DisbandedOn = committee.DisbandedOn,
                DisbandReason = committee.DisbandReason,
                Seats = seats,
                ServingMembers = seats.Count(s => s.IsServing),
                Subcommittees = subcommittees
                    .OrderBy(s => s.Name)
                    .Select(s => new CouncilCommitteeViewModel
                    {
                        Id = s.Id,
                        TraditionalCouncilId = s.TraditionalCouncilId,
                        Name = s.Name,
                        EstablishedOn = s.EstablishedOn,
                        DisbandedOn = s.DisbandedOn,
                    })
                    .ToList(),
            };
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> SaveCommitteeAsync(
            CouncilCommitteeViewModel model, CancellationToken cancellationToken = default)
        {
            if (model == null)
            {
                return new ValidationResponse("No committee was supplied.");
            }

            var name = Trimmed(model.Name);

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ValidationResponse("Give the committee a name.");
            }

            if (model.TraditionalCouncilId == Guid.Empty)
            {
                return new ValidationResponse("Name the traditional council the committee belongs to.");
            }

            var outsideScope = CouncilScope.Refuse(
                _councilContext, model.TraditionalCouncilId, "committees");

            if (outsideScope != null)
            {
                return outsideScope;
            }

            if (model.EstablishedOn == default)
            {
                return new ValidationResponse("Record the date the council established the committee.");
            }

            if (model.EstablishedOn.Date > DateTime.UtcNow.Date)
            {
                return new ValidationResponse(
                    "A committee cannot have been established in the future.");
            }

            try
            {
                var council = await _context.TraditionalCouncil.GetEntityAsync<Domain.Entities.TraditionalCouncil>(
                    c => c.Id == model.TraditionalCouncilId, cancellationToken: cancellationToken);

                if (council == null)
                {
                    return new ValidationResponse("The traditional council was not found.");
                }

                var parentCheck = await ResolveParentAsync(model, cancellationToken);

                if (parentCheck.IsError)
                {
                    return parentCheck;
                }

                var actor = GetActor();
                var now = DateTime.UtcNow;

                if (model.Id == Guid.Empty)
                {
                    var clash = await _context.CouncilCommittee.GetEntityAsync<CouncilCommittee>(
                        c => c.TraditionalCouncilId == model.TraditionalCouncilId && c.Name == name,
                        cancellationToken: cancellationToken);

                    if (clash != null)
                    {
                        return new ValidationResponse(
                            $"{council.Name} already has a committee called {name}.");
                    }

                    var created = new CouncilCommittee
                    {
                        Id = Guid.NewGuid(),
                        TraditionalCouncilId = model.TraditionalCouncilId,
                        ParentCommitteeId = model.ParentCommitteeId,
                        Name = name,
                        TermsOfReference = Trimmed(model.TermsOfReference),
                        EstablishedOn = model.EstablishedOn.Date,
                        CreatedBy = actor,
                        CreatedOn = now,
                        ModifiedBy = actor,
                        ModifiedOn = now,
                        IsActive = true,
                    };

                    await _context.CouncilCommittee.CreateEntityAsync(
                        created, cancellationToken: cancellationToken);

                    await _context.SaveChangesAsync(cancellationToken);

                    _logger.LogInformation(
                        "Committee {Name} established on council {CouncilId} by {Actor}.",
                        name, model.TraditionalCouncilId, actor);

                    return new ValidationResponse
                    {
                        Message = $"{name} has been established as a committee of {council.Name}.",
                    };
                }

                var committee = await _context.CouncilCommittee.GetEntityAsync<CouncilCommittee>(
                    c => c.Id == model.Id, asNoTracking: false, cancellationToken: cancellationToken);

                if (committee == null)
                {
                    return new ValidationResponse("The committee was not found.");
                }

                var renameClash = await _context.CouncilCommittee.GetEntityAsync<CouncilCommittee>(
                    c => c.TraditionalCouncilId == committee.TraditionalCouncilId
                        && c.Name == name
                        && c.Id != committee.Id,
                    cancellationToken: cancellationToken);

                if (renameClash != null)
                {
                    return new ValidationResponse(
                        $"{council.Name} already has another committee called {name}.");
                }

                // The council is not changed by an edit. Moving a committee between councils
                // would strand every seat on it, each of which points at a membership of the
                // council it came from; a committee of another council is a new committee.
                committee.Name = name;
                committee.TermsOfReference = Trimmed(model.TermsOfReference);
                committee.EstablishedOn = model.EstablishedOn.Date;
                committee.ParentCommitteeId = model.ParentCommitteeId;
                committee.ModifiedBy = actor;
                committee.ModifiedOn = now;

                await _context.CouncilCommittee.UpdateEntityAsync(committee);

                var saved = await _context.SaveChangesAsync(cancellationToken);

                if (saved.IsError)
                {
                    return new ValidationResponse("Failed to save the committee.");
                }

                _logger.LogInformation("Committee {CommitteeId} changed by {Actor}.", committee.Id, actor);

                return new ValidationResponse { Message = $"{name} has been saved." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save committee {CommitteeId}.", model.Id);

                return new ValidationResponse("An internal error occurred.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> DisbandCommitteeAsync(
            Guid id,
            DateTime? disbandedOn,
            string reason = null,
            CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("No committee was supplied.");
            }

            try
            {
                var committee = await _context.CouncilCommittee.GetEntityAsync<CouncilCommittee>(
                    c => c.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (committee == null)
                {
                    return new ValidationResponse("The committee was not found.");
                }

                var actor = GetActor();
                var now = DateTime.UtcNow;

                if (disbandedOn == null)
                {
                    if (committee.DisbandedOn == null)
                    {
                        return new ValidationResponse { Message = $"{committee.Name} has not been disbanded." };
                    }

                    // Reversing a disbanding does not restore the seats it closed. Those
                    // members left the committee on a date, with a reason recorded; putting
                    // them back silently would invent an unbroken service nobody recorded.
                    committee.DisbandedOn = null;
                    committee.DisbandReason = null;
                    committee.ModifiedBy = actor;
                    committee.ModifiedOn = now;

                    await _context.CouncilCommittee.UpdateEntityAsync(committee);
                    await _context.SaveChangesAsync(cancellationToken);

                    _logger.LogInformation(
                        "Committee {CommitteeId} reinstated by {Actor}.", committee.Id, actor);

                    return new ValidationResponse
                    {
                        Message = $"{committee.Name} exists again. Its previous members have "
                            + "not been put back on it.",
                    };
                }

                if (committee.DisbandedOn != null)
                {
                    return new ValidationResponse(
                        $"{committee.Name} was already disbanded on "
                        + $"{committee.DisbandedOn.Value:yyyy-MM-dd}.");
                }

                if (disbandedOn.Value.Date < committee.EstablishedOn.Date)
                {
                    return new ValidationResponse(
                        "A committee cannot be disbanded before it was established.");
                }

                if (disbandedOn.Value.Date > DateTime.UtcNow.Date)
                {
                    return new ValidationResponse("A committee cannot be disbanded in the future.");
                }

                var subcommittees = (await _context.CouncilCommittee.GetAllAsync<CouncilCommittee>(
                    filter: c => c.ParentCommitteeId == id && c.IsActive && c.DisbandedOn == null,
                    asNoTracking: true,
                    cancellationToken: cancellationToken)) ?? new List<CouncilCommittee>();

                if (subcommittees.Count > 0)
                {
                    return new ValidationResponse(
                        $"{committee.Name} still has "
                        + $"{subcommittees.Count} subcommittee{(subcommittees.Count == 1 ? string.Empty : "s")} "
                        + "in existence. Disband those first, so that what happened to them is "
                        + "recorded rather than implied.");
                }

                committee.DisbandedOn = disbandedOn.Value.Date;
                committee.DisbandReason = Trimmed(reason);
                committee.ModifiedBy = actor;
                committee.ModifiedOn = now;

                await _context.CouncilCommittee.UpdateEntityAsync(committee);

                var closed = await CloseSeatsAsync(
                    s => s.CouncilCommitteeId == id,
                    disbandedOn.Value.Date,
                    Trimmed(reason) ?? $"{committee.Name} was disbanded.",
                    actor,
                    now,
                    cancellationToken);

                var saved = await _context.SaveChangesAsync(cancellationToken);

                if (saved.IsError)
                {
                    return new ValidationResponse("Failed to disband the committee.");
                }

                _logger.LogInformation(
                    "Committee {CommitteeId} disbanded by {Actor}, closing {Seats} seats.",
                    committee.Id, actor, closed);

                return new ValidationResponse
                {
                    Message = closed == 0
                        ? $"{committee.Name} has been disbanded."
                        : $"{committee.Name} has been disbanded, and the "
                            + $"{closed} seat{(closed == 1 ? string.Empty : "s")} still open on it "
                            + $"{(closed == 1 ? "has" : "have")} been closed.",
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to disband committee {CommitteeId}.", id);

                return new ValidationResponse("An internal error occurred.");
            }
        }

        #endregion

        #region Seats

        /// <inheritdoc />
        public async Task<ValidationResponse> AssignSeatAsync(
            CouncilCommitteeSeatViewModel model, CancellationToken cancellationToken = default)
        {
            if (model == null)
            {
                return new ValidationResponse("No seat was supplied.");
            }

            if (model.CouncilCommitteeId == Guid.Empty)
            {
                return new ValidationResponse("Name the committee.");
            }

            if (model.TraditionalCouncilMemberId == Guid.Empty)
            {
                return new ValidationResponse("Name the council member taking the seat.");
            }

            if (model.ServedFrom == default)
            {
                return new ValidationResponse("Record the date the member took the seat.");
            }

            if (model.ServedUntil != null && model.ServedUntil.Value.Date < model.ServedFrom.Date)
            {
                return new ValidationResponse(
                    "A member cannot have left the committee before joining it.");
            }

            try
            {
                var committee = await _context.CouncilCommittee.GetEntityAsync<CouncilCommittee>(
                    c => c.Id == model.CouncilCommitteeId, cancellationToken: cancellationToken);

                if (committee == null)
                {
                    return new ValidationResponse("The committee was not found.");
                }

                if (committee.DisbandedOn != null)
                {
                    return new ValidationResponse(
                        $"{committee.Name} was disbanded on "
                        + $"{committee.DisbandedOn.Value:yyyy-MM-dd} and takes no new members.");
                }

                if (model.ServedFrom.Date < committee.EstablishedOn.Date)
                {
                    return new ValidationResponse(
                        $"{committee.Name} was established on "
                        + $"{committee.EstablishedOn:yyyy-MM-dd}, so nobody can have taken a seat "
                        + "on it before then.");
                }

                var member = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                    m => m.Id == model.TraditionalCouncilMemberId, cancellationToken: cancellationToken);

                if (member == null)
                {
                    return new ValidationResponse("The council member was not found.");
                }

                // A committee of this council is sat on by members of this council. Without
                // this, a member of one council could be given a seat on another's committee,
                // and the committee would appear to be made up of people who have no standing
                // on the council that formed it.
                if (member.TraditionalCouncilId != committee.TraditionalCouncilId)
                {
                    return new ValidationResponse(
                        $"That member does not serve on the council {committee.Name} belongs to, "
                        + "so they cannot sit on its committees.");
                }

                if (EndsMembership(member.MembershipStatus))
                {
                    return new ValidationResponse(
                        $"{member.Name}'s membership of the council has ended "
                        + $"({member.MembershipStatus.GetDisplayName().ToLowerInvariant()}), so they "
                        + "cannot be given a committee seat.");
                }

                var alreadySitting = await _context.CouncilCommitteeMember
                    .GetEntityAsync<CouncilCommitteeMember>(
                        s => s.CouncilCommitteeId == committee.Id
                            && s.TraditionalCouncilMemberId == member.Id
                            && s.ServedUntil == null
                            && s.IsActive,
                        cancellationToken: cancellationToken);

                if (alreadySitting != null)
                {
                    return new ValidationResponse(
                        $"{member.Name} already sits on {committee.Name} as "
                        + $"{alreadySitting.Position.GetDisplayName().ToLowerInvariant()}. End that "
                        + "seat before recording another.");
                }

                var singleOccupant = model.Position.IsSingleOccupant();

                if (singleOccupant)
                {
                    var holder = await _context.CouncilCommitteeMember
                        .GetEntityAsync<CouncilCommitteeMember>(
                            s => s.CouncilCommitteeId == committee.Id
                                && s.Position == model.Position
                                && s.ServedUntil == null
                                && s.IsActive,
                            cancellationToken: cancellationToken);

                    if (holder != null)
                    {
                        return new ValidationResponse(
                            $"{committee.Name} already has a "
                            + $"{model.Position.GetDisplayName().ToLowerInvariant()}: {holder.Name}. "
                            + "End that holding first.");
                    }
                }

                var actor = GetActor();
                var now = DateTime.UtcNow;

                var seat = new CouncilCommitteeMember
                {
                    Id = Guid.NewGuid(),
                    CouncilCommitteeId = committee.Id,
                    TraditionalCouncilMemberId = member.Id,
                    Position = model.Position,

                    // Both written from the records, never from the posted form: the council
                    // comes from the committee and the flag from the position's own rule.
                    TraditionalCouncilId = committee.TraditionalCouncilId,
                    IsSingleOccupant = singleOccupant,

                    ServedFrom = model.ServedFrom.Date,
                    ServedUntil = model.ServedUntil?.Date,
                    EndReason = Trimmed(model.EndReason),
                    Name = member.Name,
                    CreatedBy = actor,
                    CreatedOn = now,
                    ModifiedBy = actor,
                    ModifiedOn = now,
                    IsActive = true,
                };

                await _context.CouncilCommitteeMember.CreateEntityAsync(
                    seat, cancellationToken: cancellationToken);

                var saved = await _context.SaveChangesAsync(cancellationToken);

                if (saved.IsError)
                {
                    return new ValidationResponse("Failed to record the committee seat.");
                }

                _logger.LogInformation(
                    "{Member} seated on committee {CommitteeId} as {Position} by {Actor}.",
                    member.Name, committee.Id, model.Position, actor);

                return new ValidationResponse
                {
                    Message = $"{member.Name} sits on {committee.Name} as "
                        + $"{model.Position.GetDisplayName().ToLowerInvariant()}.",
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Failed to seat member on committee {CommitteeId}.", model.CouncilCommitteeId);

                return new ValidationResponse("An internal error occurred.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> EndSeatAsync(
            Guid id,
            DateTime servedUntil,
            string reason,
            CancellationToken cancellationToken = default)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("No seat was supplied.");
            }

            if (string.IsNullOrWhiteSpace(reason))
            {
                return new ValidationResponse("Say why the member left the committee.");
            }

            try
            {
                var seat = await _context.CouncilCommitteeMember
                    .GetEntityAsync<CouncilCommitteeMember>(
                        s => s.Id == id, asNoTracking: false, cancellationToken: cancellationToken);

                if (seat == null)
                {
                    return new ValidationResponse("The committee seat was not found.");
                }

                if (seat.ServedUntil != null)
                {
                    return new ValidationResponse(
                        $"That seat already ended on {seat.ServedUntil.Value:yyyy-MM-dd}.");
                }

                if (servedUntil.Date < seat.ServedFrom.Date)
                {
                    return new ValidationResponse(
                        "A member cannot have left the committee before joining it.");
                }

                var actor = GetActor();

                seat.ServedUntil = servedUntil.Date;
                seat.EndReason = Trimmed(reason);
                seat.ModifiedBy = actor;
                seat.ModifiedOn = DateTime.UtcNow;

                await _context.CouncilCommitteeMember.UpdateEntityAsync(seat);

                var saved = await _context.SaveChangesAsync(cancellationToken);

                if (saved.IsError)
                {
                    return new ValidationResponse("Failed to end the committee seat.");
                }

                _logger.LogInformation("Committee seat {SeatId} ended by {Actor}.", id, actor);

                return new ValidationResponse
                {
                    Message = $"{seat.Name} left the committee on {servedUntil:yyyy-MM-dd}.",
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to end committee seat {SeatId}.", id);

                return new ValidationResponse("An internal error occurred.");
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<CouncilMemberCommitteeViewModel>> GetMemberCommitteesAsync(
            Guid traditionalCouncilMemberId, CancellationToken cancellationToken = default)
        {
            if (traditionalCouncilMemberId == Guid.Empty)
            {
                return Enumerable.Empty<CouncilMemberCommitteeViewModel>();
            }

            // The membership is resolved first so that this read passes through the membership's
            // own filters. Phase H found a leak of exactly this shape: a child table queried
            // straight by its parent's identifier answers for a parent the caller may not be
            // allowed to see.
            var member = await _context.CouncilMembers.GetEntityAsync<TraditionalCouncilMembers>(
                m => m.Id == traditionalCouncilMemberId, cancellationToken: cancellationToken);

            if (member == null)
            {
                return Enumerable.Empty<CouncilMemberCommitteeViewModel>();
            }

            var seats = (await _context.CouncilCommitteeMember.GetAllAsync<CouncilCommitteeMember>(
                filter: s => s.TraditionalCouncilMemberId == member.Id && s.IsActive,
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<CouncilCommitteeMember>();

            if (seats.Count == 0)
            {
                return Enumerable.Empty<CouncilMemberCommitteeViewModel>();
            }

            var committeeIds = seats.Select(s => s.CouncilCommitteeId).Distinct().ToList();

            var committees = (await _context.CouncilCommittee.GetAllAsync<CouncilCommittee>(
                filter: c => committeeIds.Contains(c.Id),
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<CouncilCommittee>();

            var parentIds = committees
                .Where(c => c.ParentCommitteeId != null)
                .Select(c => c.ParentCommitteeId.Value)
                .Distinct()
                .ToList();

            var parents = parentIds.Count == 0
                ? new List<CouncilCommittee>()
                : (await _context.CouncilCommittee.GetAllAsync<CouncilCommittee>(
                    filter: c => parentIds.Contains(c.Id),
                    asNoTracking: true,
                    cancellationToken: cancellationToken)) ?? new List<CouncilCommittee>();

            var byId = committees.ToDictionary(c => c.Id);
            var parentsById = parents.GroupBy(p => p.Id).ToDictionary(g => g.Key, g => g.First().Name);

            return seats
                .Where(s => byId.ContainsKey(s.CouncilCommitteeId))
                .Select(s =>
                {
                    var committee = byId[s.CouncilCommitteeId];

                    return new CouncilMemberCommitteeViewModel
                    {
                        Id = s.Id,
                        CouncilCommitteeId = committee.Id,
                        CommitteeName = committee.Name,
                        ParentCommitteeName = committee.ParentCommitteeId is Guid parent
                            && parentsById.TryGetValue(parent, out var parentName) ? parentName : null,
                        Position = s.Position,
                        PositionName = s.Position.GetDisplayName(),
                        ServedFrom = s.ServedFrom,
                        ServedUntil = s.ServedUntil,
                        EndReason = s.EndReason,
                        IsCommitteeDisbanded = committee.DisbandedOn != null,
                    };
                })
                .OrderByDescending(s => s.IsServing)
                .ThenBy(s => s.CommitteeName)
                .ToList();
        }

        #endregion

        #region Private Methods

        /// <summary>Reads the seats on several committees, current ones first within each.</summary>
        /// <param name="committeeIds">The committees.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The seats, grouped by committee; committees with none are absent.</returns>
        /// <remarks>
        /// Takes a collection rather than one identifier so that the list screen and the
        /// single-committee read share it. They did not share it at first, and the list's own
        /// version filled a count and left the seats empty - the screen then said nobody was
        /// seated on any committee. Two loaders answering the same question is how that
        /// happens; one cannot drift from itself.
        /// </remarks>
        private async Task<Dictionary<Guid, IReadOnlyList<CouncilCommitteeSeatViewModel>>> GetSeatsAsync(
            IReadOnlyCollection<Guid> committeeIds, CancellationToken cancellationToken)
        {
            var empty = new Dictionary<Guid, IReadOnlyList<CouncilCommitteeSeatViewModel>>();

            if (committeeIds.Count == 0)
            {
                return empty;
            }

            var seats = (await _context.CouncilCommitteeMember.GetAllAsync<CouncilCommitteeMember>(
                filter: s => committeeIds.Contains(s.CouncilCommitteeId) && s.IsActive,
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<CouncilCommitteeMember>();

            if (seats.Count == 0)
            {
                return empty;
            }

            var memberIds = seats.Select(s => s.TraditionalCouncilMemberId).Distinct().ToList();

            var members = (await _context.CouncilMembers.GetAllAsync<TraditionalCouncilMembers>(
                filter: m => memberIds.Contains(m.Id),
                asNoTracking: true,
                cancellationToken: cancellationToken)) ?? new List<TraditionalCouncilMembers>();

            var byId = members.GroupBy(m => m.Id).ToDictionary(g => g.Key, g => g.First());

            return seats
                .Select(s => new CouncilCommitteeSeatViewModel
                {
                    Id = s.Id,
                    CouncilCommitteeId = s.CouncilCommitteeId,
                    TraditionalCouncilMemberId = s.TraditionalCouncilMemberId,
                    MemberName = byId.TryGetValue(s.TraditionalCouncilMemberId, out var m)
                        ? m.Name
                        : s.Name,
                    CouncilPositionName = byId.TryGetValue(s.TraditionalCouncilMemberId, out var cm)
                        ? cm.Position.GetDisplayName()
                        : null,
                    Position = s.Position,
                    PositionName = s.Position.GetDisplayName(),
                    ServedFrom = s.ServedFrom,
                    ServedUntil = s.ServedUntil,
                    EndReason = s.EndReason,
                })
                .GroupBy(s => s.CouncilCommitteeId)
                .ToDictionary(
                    g => g.Key,
                    g => (IReadOnlyList<CouncilCommitteeSeatViewModel>)g
                        .OrderByDescending(s => s.IsServing)

                        // The named offices before the ordinary members, then by ordinal.
                        // Not the raw ordinal, which is what this was and which put the
                        // ordinary members above the chairperson on screen: eCommitteePosition
                        // numbers Member 0 so that it is the default of an unset field, the
                        // same convention the council position enum follows. The stored
                        // ordinal and the reading order are two different things.
                        .ThenBy(s => s.Position == eCommitteePosition.Member ? 1 : 0)
                        .ThenBy(s => s.Position)
                        .ThenBy(s => s.MemberName)
                        .ToList());
        }

        /// <summary>
        /// Closes every open seat matching a predicate, in one pass.
        /// </summary>
        /// <param name="match">Which seats to close.</param>
        /// <param name="endedOn">The date they ended.</param>
        /// <param name="reason">Why.</param>
        /// <param name="actor">The acting user, for the audit columns.</param>
        /// <param name="now">The modification timestamp.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>How many seats were closed.</returns>
        /// <remarks>
        /// Used by both disbanding a committee and ending a membership, which are the two
        /// events that close seats nobody asked to close. <c>asNoTracking: false</c>, because
        /// these rows are being written.
        /// </remarks>
        private async Task<int> CloseSeatsAsync(
            System.Linq.Expressions.Expression<Func<CouncilCommitteeMember, bool>> match,
            DateTime endedOn,
            string reason,
            string actor,
            DateTime now,
            CancellationToken cancellationToken)
        {
            var open = (await _context.CouncilCommitteeMember.GetAllAsync<CouncilCommitteeMember>(
                filter: match,
                asNoTracking: false,
                cancellationToken: cancellationToken)) ?? new List<CouncilCommitteeMember>();

            var closed = 0;

            foreach (var seat in open.Where(s => s.ServedUntil == null && s.IsActive))
            {
                // A seat that began after the closing date would otherwise be written with an
                // end before its start. It closes on its own start date instead: the member
                // held it for no time at all, which is what the dates then say.
                seat.ServedUntil = endedOn < seat.ServedFrom.Date ? seat.ServedFrom.Date : endedOn;
                seat.EndReason = reason;
                seat.ModifiedBy = actor;
                seat.ModifiedOn = now;

                await _context.CouncilCommitteeMember.UpdateEntityAsync(seat);

                closed++;
            }

            return closed;
        }

        /// <summary>
        /// Checks the parent a committee is being filed under.
        /// </summary>
        /// <param name="model">The committee being saved.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A failure where the parent cannot stand, otherwise success.</returns>
        /// <remarks>
        /// Three refusals, and the third is the one that matters. A committee cannot be its own
        /// parent; a parent must belong to the same council; and a subcommittee may not itself
        /// have subcommittees. Without the last, a self-referencing table with no depth limit
        /// admits a chain as long as somebody cares to build, and every screen that renders the
        /// structure has to defend itself against a cycle.
        /// </remarks>
        private async Task<ValidationResponse> ResolveParentAsync(
            CouncilCommitteeViewModel model, CancellationToken cancellationToken)
        {
            if (model.ParentCommitteeId == null || model.ParentCommitteeId == Guid.Empty)
            {
                return new ValidationResponse();
            }

            if (model.ParentCommitteeId == model.Id)
            {
                return new ValidationResponse("A committee cannot be a subcommittee of itself.");
            }

            var parent = await _context.CouncilCommittee.GetEntityAsync<CouncilCommittee>(
                c => c.Id == model.ParentCommitteeId.Value, cancellationToken: cancellationToken);

            if (parent == null)
            {
                return new ValidationResponse("The parent committee was not found.");
            }

            if (parent.TraditionalCouncilId != model.TraditionalCouncilId)
            {
                return new ValidationResponse(
                    "A subcommittee has to sit under a committee of the same traditional council.");
            }

            if (parent.ParentCommitteeId != null)
            {
                return new ValidationResponse(
                    $"{parent.Name} is itself a subcommittee. A subcommittee cannot have "
                    + "subcommittees of its own.");
            }

            if (parent.DisbandedOn != null)
            {
                return new ValidationResponse(
                    $"{parent.Name} has been disbanded, so nothing can be filed under it.");
            }

            // A committee that already has subcommittees cannot become one itself, for the same
            // reason as above - it would leave its children two levels down.
            if (model.Id != Guid.Empty)
            {
                var children = (await _context.CouncilCommittee.GetAllAsync<CouncilCommittee>(
                    filter: c => c.ParentCommitteeId == model.Id && c.IsActive,
                    asNoTracking: true,
                    cancellationToken: cancellationToken)) ?? new List<CouncilCommittee>();

                if (children.Count > 0)
                {
                    return new ValidationResponse(
                        "That committee has subcommittees of its own, so it cannot become a "
                        + "subcommittee.");
                }
            }

            return new ValidationResponse();
        }

        /// <summary>Whether a membership status means the person has left the council.</summary>
        /// <param name="status">The status.</param>
        /// <returns><see langword="true"/> where the membership has ended.</returns>
        /// <remarks>
        /// The same five statuses the membership service treats as ending a membership. Kept in
        /// step by both reading the enum rather than a copy of the list.
        /// </remarks>
        private static bool EndsMembership(eAppointmentStatus status)
            => status is eAppointmentStatus.Resigned
                or eAppointmentStatus.Retired
                or eAppointmentStatus.Deceased
                or eAppointmentStatus.Dismissed
                or eAppointmentStatus.TermExpired;

        /// <summary>Trims a value, returning null where nothing is left.</summary>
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
