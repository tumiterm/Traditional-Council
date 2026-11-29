// <copyright file="DeathReportService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    16/Jun/2025 18:58 PM
// Purpose:         Defines the DeathReportService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Burial
{
    /// <summary>
    /// Service responsible for managing death report operations.
    /// </summary>
    /// <remarks>
    /// A death report owns its burial record: the two are written together, in one save, along
    /// with the deceased flag on the member and the status of the plot. Before this they were
    /// three separate saves across a service and a controller, so a failure part-way left a
    /// death report with nobody marked deceased and a plot still on offer.
    /// </remarks>
    public class DeathReportService : IDeathReportService
    {
        #region Private Fields

        /// <summary>Actor recorded when no user is signed in.</summary>
        private const string SystemActor = "System";

        /// <summary>
        /// Everything the death report screens read: the deceased and their village, the burial
        /// with its plot and cemetery, and the funeral parlour.
        /// </summary>
        private const string ReportIncludes =
            "CommunityMember,CommunityMember.Village,BurialRecord,BurialRecord.BurialSite,"
            + "BurialRecord.BurialSite.Cemetery,BurialRecord.ServiceProviders,YardBurialApproval";

        private readonly IUnitOfWork _context;
        private readonly ILogger<DeathReportService> _logger;
        private readonly IMapper _mapper;
        private readonly ICurrentUserContext _currentUser;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="DeathReportService"/> class.
        /// </summary>
        /// <param name="context">The unit of work.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        /// <param name="currentUser">The signed-in user, recorded on the audit columns.</param>
        public DeathReportService(
            IUnitOfWork context,
            ILogger<DeathReportService> logger,
            IMapper mapper,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <summary>
        /// Records a death and the burial arranged for it.
        /// </summary>
        /// <param name="deathReportViewModel">The posted death report.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// <para>
        /// The entity graph is built from foreign keys alone. It used to be built by assigning
        /// the view model's own <c>CommunityMember</c>, <c>BurialSite</c>, <c>ServiceProviders</c>
        /// and even a second <c>DeathReport</c> straight onto it, which handed the change tracker
        /// whatever a request chose to post under those names — rows to insert or overwrite,
        /// not references to existing ones.
        /// </para>
        /// <para>
        /// The duplicate check is on the member alone. It used to be on member and date
        /// together, while the database holds a unique index on the member, so a second report
        /// for the same person on a different date passed the application check and then came
        /// back as a raw constraint violation under a generic message.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> AddDeathReportAsync(DeathReportViewModel deathReportViewModel)
        {
            Guard.AgainstNull(deathReportViewModel, nameof(deathReportViewModel));

            try
            {
                var member = await _context.CommunityMembers.GetEntityAsync<CommunityMember>(
                    cm => cm.Id == deathReportViewModel.CommunityMemberId,
                    asNoTracking: false);

                var validation = ValidateCore(deathReportViewModel, member);

                if (validation.IsError)
                {
                    return validation;
                }

                if (member.IsDeceased)
                {
                    return new ValidationResponse(
                        "That community member is already recorded as deceased.");
                }

                var alreadyReported = await _context.DeathReport.DoesEntityExistAsync<DeathReport>(
                    dr => dr.CommunityMemberId == deathReportViewModel.CommunityMemberId);

                if (alreadyReported)
                {
                    return new ValidationResponse(
                        "A death report for this community member already exists.");
                }

                if (deathReportViewModel.ServiceProvidersId.HasValue
                    && deathReportViewModel.ServiceProvidersId.Value != Guid.Empty)
                {
                    var providerExists = await _context.ServiceProvider
                        .DoesEntityExistAsync<ServiceProviders>(
                            sp => sp.Id == deathReportViewModel.ServiceProvidersId.Value);

                    if (!providerExists)
                    {
                        return new ValidationResponse("That funeral parlour could not be found.");
                    }
                }

                var (plot, plotValidation) = await ResolvePlotAsync(
                    deathReportViewModel.BurialPreference,
                    deathReportViewModel.BurialSiteId,
                    currentPlotId: null);

                if (plotValidation.IsError)
                {
                    return plotValidation;
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                var deathReportId = Guid.NewGuid();

                var deathReport = new DeathReport
                {
                    Id = deathReportId,
                    CommunityMemberId = deathReportViewModel.CommunityMemberId,
                    DateOfDeath = deathReportViewModel.DateOfDeath.Date,
                    Notes = deathReportViewModel.Notes?.Trim(),
                    Name = "DeathReport",
                    IsActive = true,
                    CreatedBy = actor,
                    CreatedOn = timestamp,
                    ModifiedBy = actor,
                    ModifiedOn = timestamp,
                    BurialRecord = new BurialRecord
                    {
                        Id = Guid.NewGuid(),
                        DeathReportId = deathReportId,
                        BurialDate = deathReportViewModel.BurialDate.Date,
                        CeremonyDetails = deathReportViewModel.CeremonyDetails?.Trim(),
                        BurialPreference = deathReportViewModel.BurialPreference,
                        BurialType = deathReportViewModel.BurialType,

                        // Foreign keys only. Never the navigation properties: those would be
                        // whatever the request posted.
                        BurialSiteId = plot?.Id,
                        ServiceProvidersId = NormaliseId(deathReportViewModel.ServiceProvidersId),

                        Name = "BurialRecord",
                        IsActive = true,
                        CreatedBy = actor,
                        CreatedOn = timestamp,
                        ModifiedBy = actor,
                        ModifiedOn = timestamp,
                    },
                };

                // A burial outside a council cemetery needs the council's consent, and the
                // request for it is raised here rather than left to a separate screen - so a
                // home or private-farm burial cannot be recorded without one, which is what
                // happened while YardBurialApproval had no service at all.
                if (deathReportViewModel.BurialPreference != eBurialPreference.Cemetery)
                {
                    deathReport.YardBurialApproval = new YardBurialApproval
                    {
                        Id = Guid.NewGuid(),
                        DeathReportId = deathReportId,
                        ApprovalStatus = eYardBurialApprovalStatus.Pending,
                        RequestReason = deathReportViewModel.YardBurialReason?.Trim(),
                        Name = "YardBurialApproval",
                        IsActive = true,
                        CreatedBy = actor,
                        CreatedOn = timestamp,
                        ModifiedBy = actor,
                        ModifiedOn = timestamp,
                    };
                }

                await _context.DeathReport.CreateEntityAsync(deathReport);

                // The member and the plot are tracked, so these ride along on the same save:
                // the death, the burial, the deceased flag and the plot status either all land
                // or none of them do. The deceased flag used to be set by the controller after
                // the fact, through a full round-trip update of the member whose result nothing
                // checked, so a failure there left a death report for a living member.
                member.IsDeceased = true;
                member.ModifiedBy = actor;
                member.ModifiedOn = timestamp;

                if (plot != null)
                {
                    plot.BurialPlotStatus = eBurialPlotStatus.Sold;
                    plot.ModifiedBy = actor;
                    plot.ModifiedOn = timestamp;
                }

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError(
                        "Failed to save death report {DeathReportId} for member {MemberId}.",
                        deathReportId,
                        deathReportViewModel.CommunityMemberId);

                    return new ValidationResponse("The death report could not be saved.");
                }

                _logger.LogInformation(
                    "Logged death report {DeathReportId} for member {MemberId}; plot {BurialSiteId}.",
                    deathReportId,
                    deathReportViewModel.CommunityMemberId,
                    plot?.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to create death report for community member {CommunityMemberId}.",
                    deathReportViewModel.CommunityMemberId);

                return new ValidationResponse("An error occurred while creating the death report.");
            }
        }

        /// <summary>
        /// Withdraws a death report that was logged in error.
        /// </summary>
        /// <param name="deathReportViewModel">The view model carrying the identifier to withdraw.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// <para>
        /// This used to call the repository soft delete, whose only mutation is commented out,
        /// so it reported success and changed nothing.
        /// </para>
        /// <para>
        /// A death report is never removed: the row is the parent of the burial record, which
        /// cascades, and a burial is a permanent record. Withdrawing it deactivates the report,
        /// lifts the deceased flag from the member and frees the plot, because the whole point
        /// of withdrawing is that the person is not dead.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> DeleteDeathReportAsync(DeathReportViewModel deathReportViewModel)
        {
            Guard.AgainstNull(deathReportViewModel, nameof(deathReportViewModel));

            if (deathReportViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A death report identifier is required.");
            }

            try
            {
                var deathReport = await _context.DeathReport.GetEntityAsync<DeathReport>(
                    dr => dr.Id == deathReportViewModel.Id,
                    includes: "BurialRecord,YardBurialApproval",
                    asNoTracking: false);

                if (deathReport == null)
                {
                    return new ValidationResponse("That death report could not be found.");
                }

                if (!deathReport.IsActive)
                {
                    return new ValidationResponse("That death report has already been withdrawn.");
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                deathReport.IsActive = false;
                deathReport.ModifiedBy = actor;
                deathReport.ModifiedOn = timestamp;

                if (deathReport.BurialRecord != null)
                {
                    deathReport.BurialRecord.IsActive = false;
                    deathReport.BurialRecord.ModifiedBy = actor;
                    deathReport.BurialRecord.ModifiedOn = timestamp;

                    if (deathReport.BurialRecord.BurialSiteId.HasValue)
                    {
                        var plot = await _context.BurialSite.GetEntityAsync<BurialSite>(
                            bs => bs.Id == deathReport.BurialRecord.BurialSiteId.Value,
                            asNoTracking: false);

                        if (plot != null)
                        {
                            plot.BurialPlotStatus = eBurialPlotStatus.Available;
                            plot.ModifiedBy = actor;
                            plot.ModifiedOn = timestamp;
                        }

                        deathReport.BurialRecord.BurialSiteId = null;
                    }
                }

                // The approval request goes with the death report. Leaving it active would put
                // a decision in the queue for a death that is no longer recorded.
                if (deathReport.YardBurialApproval != null)
                {
                    deathReport.YardBurialApproval.IsActive = false;
                    deathReport.YardBurialApproval.ModifiedBy = actor;
                    deathReport.YardBurialApproval.ModifiedOn = timestamp;
                }

                var member = await _context.CommunityMembers.GetEntityAsync<CommunityMember>(
                    cm => cm.Id == deathReport.CommunityMemberId,
                    asNoTracking: false);

                if (member != null)
                {
                    member.IsDeceased = false;
                    member.ModifiedBy = actor;
                    member.ModifiedOn = timestamp;
                }

                await _context.DeathReport.UpdateEntityAsync(deathReport);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The death report could not be withdrawn.");
                }

                _logger.LogInformation(
                    "Withdrew death report {DeathReportId} for member {MemberId}.",
                    deathReport.Id,
                    deathReport.CommunityMemberId);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while withdrawing the death report.");
                return new ValidationResponse("An error occurred while withdrawing the death report.");
            }
        }

        /// <summary>
        /// Retrieves the active death reports, most recent death first.
        /// </summary>
        /// <returns>
        /// An <see cref="IEnumerable{DeathReportViewModel}"/> of reports, or an empty collection
        /// if there are none.
        /// </returns>
        /// <remarks>
        /// This used to load bare rows with no includes at all, so every report came back with
        /// no deceased, no plot and no parlour — a list of dates and nothing else — and in no
        /// particular order.
        /// </remarks>
        public async Task<IEnumerable<DeathReportViewModel>> GetAllDeathReportsAsync()
        {
            try
            {
                var deathReports = await _context.DeathReport.GetAllAsync<DeathReport>(
                    filter: dr => dr.IsActive,
                    includes: ReportIncludes,
                    sort: q => q.OrderByDescending(dr => dr.DateOfDeath));

                if (deathReports == null || deathReports.Count == 0)
                {
                    _logger.LogInformation("No active death reports found.");
                    return Enumerable.Empty<DeathReportViewModel>();
                }

                return _mapper.Map<IEnumerable<DeathReportViewModel>>(deathReports);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving death reports.");
                throw;
            }
        }

        /// <summary>
        /// Retrieves a death report by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the death report.</param>
        /// <returns>
        /// A <see cref="DeathReportViewModel"/>, or null when there is no such report.
        /// </returns>
        public async Task<DeathReportViewModel> GetDeathReportByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            try
            {
                var deathReport = await _context.DeathReport.GetEntityAsync<DeathReport>(
                    dr => dr.Id == id,
                    includes: ReportIncludes);

                if (deathReport == null)
                {
                    _logger.LogInformation("Death report {DeathReportId} was not found.", id);
                    return null;
                }

                return _mapper.Map<DeathReportViewModel>(deathReport);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving death report {DeathReportId}.", id);
                throw;
            }
        }

        /// <summary>
        /// Retrieves the death report for a community member, if there is one.
        /// </summary>
        /// <param name="communityMemberId">The community member to look up.</param>
        /// <returns>
        /// A <see cref="DeathReportViewModel"/>, or null when the member has no death report.
        /// </returns>
        /// <remarks>
        /// Returns null rather than throwing when nothing matches. Having no death report is the
        /// normal state of a living member, and the previous guard turned that ordinary answer
        /// into an unhandled exception for every caller that asked.
        /// </remarks>
        public async Task<DeathReportViewModel> GetDeathReportByCommunityMemberIdAsync(Guid communityMemberId)
        {
            if (communityMemberId == Guid.Empty)
            {
                return null;
            }

            try
            {
                var deathReport = await _context.DeathReport.GetEntityAsync<DeathReport>(
                    dr => dr.CommunityMemberId == communityMemberId && dr.IsActive,
                    includes: ReportIncludes);

                if (deathReport == null)
                {
                    _logger.LogInformation(
                        "Community member {CommunityMemberId} has no active death report.",
                        communityMemberId);

                    return null;
                }

                return _mapper.Map<DeathReportViewModel>(deathReport);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "An error occurred while retrieving the death report for member {CommunityMemberId}.",
                    communityMemberId);

                throw;
            }
        }

        /// <summary>
        /// Updates an existing death report and its burial details.
        /// </summary>
        /// <param name="deathReportViewModel">The view model containing the updated details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating success or carrying the reason it failed.
        /// </returns>
        /// <remarks>
        /// <para>
        /// This method used to load a <c>BurialSite</c> whose identifier equalled the death
        /// report's, map a death report view model onto it, and save that. No such plot exists,
        /// so the guard threw and every attempt to correct a death report came back as a generic
        /// error — the method had never worked.
        /// </para>
        /// <para>
        /// Moving a burial to a different plot frees the old one and takes the new one, in the
        /// same save.
        /// </para>
        /// </remarks>
        public async Task<ValidationResponse> UpdateDeathReportAsync(DeathReportViewModel deathReportViewModel)
        {
            Guard.AgainstNull(deathReportViewModel, nameof(deathReportViewModel));

            if (deathReportViewModel.Id == Guid.Empty)
            {
                return new ValidationResponse("A death report identifier is required.");
            }

            try
            {
                var deathReport = await _context.DeathReport.GetEntityAsync<DeathReport>(
                    dr => dr.Id == deathReportViewModel.Id,
                    includes: "BurialRecord,YardBurialApproval",
                    asNoTracking: false);

                if (deathReport == null)
                {
                    return new ValidationResponse("That death report could not be found.");
                }

                var member = await _context.CommunityMembers.GetEntityAsync<CommunityMember>(
                    cm => cm.Id == deathReport.CommunityMemberId);

                // The deceased is not changeable: a report is about one person. Validate against
                // the member already on the report rather than whatever was posted.
                var forValidation = deathReportViewModel with
                {
                    CommunityMemberId = deathReport.CommunityMemberId,
                };

                var validation = ValidateCore(forValidation, member);

                if (validation.IsError)
                {
                    return validation;
                }

                var currentPlotId = deathReport.BurialRecord?.BurialSiteId;

                var (plot, plotValidation) = await ResolvePlotAsync(
                    deathReportViewModel.BurialPreference,
                    deathReportViewModel.BurialSiteId,
                    currentPlotId);

                if (plotValidation.IsError)
                {
                    return plotValidation;
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                deathReport.DateOfDeath = deathReportViewModel.DateOfDeath.Date;
                deathReport.Notes = deathReportViewModel.Notes?.Trim();
                deathReport.ModifiedBy = actor;
                deathReport.ModifiedOn = timestamp;

                if (deathReport.BurialRecord == null)
                {
                    deathReport.BurialRecord = new BurialRecord
                    {
                        Id = Guid.NewGuid(),
                        DeathReportId = deathReport.Id,
                        Name = "BurialRecord",
                        IsActive = true,
                        CreatedBy = actor,
                        CreatedOn = timestamp,
                    };
                }

                var burialRecord = deathReport.BurialRecord;

                burialRecord.BurialDate = deathReportViewModel.BurialDate.Date;
                burialRecord.CeremonyDetails = deathReportViewModel.CeremonyDetails?.Trim();
                burialRecord.BurialPreference = deathReportViewModel.BurialPreference;
                burialRecord.BurialType = deathReportViewModel.BurialType;
                burialRecord.ServiceProvidersId = NormaliseId(deathReportViewModel.ServiceProvidersId);
                burialRecord.ModifiedBy = actor;
                burialRecord.ModifiedOn = timestamp;

                var newPlotId = plot?.Id;

                if (currentPlotId != newPlotId)
                {
                    if (currentPlotId.HasValue)
                    {
                        var previousPlot = await _context.BurialSite.GetEntityAsync<BurialSite>(
                            bs => bs.Id == currentPlotId.Value,
                            asNoTracking: false);

                        if (previousPlot != null)
                        {
                            previousPlot.BurialPlotStatus = eBurialPlotStatus.Available;
                            previousPlot.ModifiedBy = actor;
                            previousPlot.ModifiedOn = timestamp;
                        }
                    }

                    if (plot != null)
                    {
                        plot.BurialPlotStatus = eBurialPlotStatus.Sold;
                        plot.ModifiedBy = actor;
                        plot.ModifiedOn = timestamp;
                    }

                    burialRecord.BurialSiteId = newPlotId;
                }

                // Moving a burial into or out of a council cemetery changes whether the council
                // has anything to decide.
                if (deathReportViewModel.BurialPreference == eBurialPreference.Cemetery)
                {
                    // Into a cemetery: there is nothing left to approve. The request is
                    // deactivated rather than deleted, so a decision already taken stays on
                    // the record.
                    if (deathReport.YardBurialApproval != null && deathReport.YardBurialApproval.IsActive)
                    {
                        deathReport.YardBurialApproval.IsActive = false;
                        deathReport.YardBurialApproval.ModifiedBy = actor;
                        deathReport.YardBurialApproval.ModifiedOn = timestamp;
                    }
                }
                else if (deathReport.YardBurialApproval == null)
                {
                    // Out of a cemetery for the first time: raise the request.
                    deathReport.YardBurialApproval = new YardBurialApproval
                    {
                        Id = Guid.NewGuid(),
                        DeathReportId = deathReport.Id,
                        ApprovalStatus = eYardBurialApprovalStatus.Pending,
                        RequestReason = deathReportViewModel.YardBurialReason?.Trim(),
                        Name = "YardBurialApproval",
                        IsActive = true,
                        CreatedBy = actor,
                        CreatedOn = timestamp,
                        ModifiedBy = actor,
                        ModifiedOn = timestamp,
                    };
                }
                else
                {
                    // Still outside a cemetery. The reason may have been corrected; a decision
                    // already taken is not reopened, because the enum has no state for that and
                    // the council has not asked for it. Changing the reason after a decision is
                    // listed in the audit as still open.
                    var approval = deathReport.YardBurialApproval;

                    approval.IsActive = true;
                    approval.RequestReason = deathReportViewModel.YardBurialReason?.Trim();
                    approval.ModifiedBy = actor;
                    approval.ModifiedOn = timestamp;
                }

                await _context.DeathReport.UpdateEntityAsync(deathReport);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The death report could not be updated.");
                }

                _logger.LogInformation("Updated death report {DeathReportId}.", deathReport.Id);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the death report.");
                return new ValidationResponse("An error occurred while updating the death report.");
            }
        }


        /// <summary>
        /// Counts the active death reports, for the metric tiles on the configuration screen.
        /// </summary>
        /// <returns>The number of active death reports.</returns>
        public async Task<int> GetDeathReportCountAsync()
        {
            try
            {
                return await _context.DeathReport.CountAsync<DeathReport>(dr => dr.IsActive);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while counting death reports.");
                return 0;
            }
        }
        #region Helpers

        /// <summary>
        /// Checks the parts of a death report that do not depend on the plot.
        /// </summary>
        /// <param name="model">The posted death report.</param>
        /// <param name="member">The deceased, already loaded, or null when not found.</param>
        /// <returns>A successful response, or the first reason the report was rejected.</returns>
        /// <remarks>
        /// The old service had a <c>ValidateDeathReportViewModel</c> that threw on failure and
        /// was never called from anywhere, so nothing checked the dates at all: the form left
        /// both date fields optional, and an unset date reached the column as 0001-01-01.
        /// </remarks>
        private static ValidationResponse ValidateCore(DeathReportViewModel model, CommunityMember member)
        {
            if (model.CommunityMemberId == Guid.Empty)
            {
                return new ValidationResponse("A community member is required.");
            }

            if (member == null)
            {
                return new ValidationResponse("That community member could not be found.");
            }

            if (!member.IsActive)
            {
                return new ValidationResponse(
                    "That community member's record is not active, so a death cannot be logged against it.");
            }

            if (model.DateOfDeath == default)
            {
                return new ValidationResponse("A date of death is required.");
            }

            var today = DateTime.UtcNow.Date;

            if (model.DateOfDeath.Date > today)
            {
                return new ValidationResponse("A date of death cannot be in the future.");
            }

            if (member.DateOfBirth != default && model.DateOfDeath.Date < member.DateOfBirth.Date)
            {
                return new ValidationResponse("A date of death cannot be before the date of birth.");
            }

            if (model.BurialDate == default)
            {
                return new ValidationResponse("A burial date is required.");
            }

            if (model.BurialDate.Date < model.DateOfDeath.Date)
            {
                return new ValidationResponse("A burial cannot take place before the death.");
            }

            if (!Enum.IsDefined(typeof(eBurialPreference), model.BurialPreference))
            {
                return new ValidationResponse("Select a valid burial preference.");
            }

            if (!Enum.IsDefined(typeof(eBurialType), model.BurialType))
            {
                return new ValidationResponse("Select a valid burial type.");
            }

            // A burial outside a council cemetery raises a request for the council to rule on,
            // and a request that does not say what is being asked for, or why, is not something
            // anyone can rule on.
            if (model.BurialPreference != eBurialPreference.Cemetery)
            {
                if (string.IsNullOrWhiteSpace(model.YardBurialReason))
                {
                    return new ValidationResponse(
                        "A burial outside a council cemetery needs a reason, which the council has to approve.");
                }

                if (model.YardBurialReason.Trim().Length > 800)
                {
                    return new ValidationResponse("That reason is longer than 800 characters.");
                }
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Works out which plot a burial should use, and whether it may.
        /// </summary>
        /// <param name="preference">Where the family wants the burial to take place.</param>
        /// <param name="requestedPlotId">The plot that was posted, if any.</param>
        /// <param name="currentPlotId">
        /// The plot the burial already holds, on an update, so keeping the same plot is not read
        /// as taking an occupied one.
        /// </param>
        /// <returns>
        /// The tracked plot to use — null for a burial that is not in a cemetery — and the
        /// outcome of the checks.
        /// </returns>
        /// <remarks>
        /// A plot is only meaningful for a cemetery burial. The form marked the plot as required
        /// for every preference, including Home, so a yard burial could not be recorded at all
        /// while <c>BurialRecord.BurialSiteId</c> was nullable precisely so that it could.
        /// </remarks>
        private async Task<(BurialSite Plot, ValidationResponse Response)> ResolvePlotAsync(
            eBurialPreference preference,
            Guid? requestedPlotId,
            Guid? currentPlotId)
        {
            var plotId = NormaliseId(requestedPlotId);

            if (preference != eBurialPreference.Cemetery)
            {
                // Anything posted under BurialSiteId is ignored rather than stored: a home or
                // farm burial does not occupy a cemetery plot.
                return (null, new ValidationResponse());
            }

            if (!plotId.HasValue)
            {
                return (null, new ValidationResponse(
                    "A burial plot is required for a cemetery burial."));
            }

            var plot = await _context.BurialSite.GetEntityAsync<BurialSite>(
                bs => bs.Id == plotId.Value,
                includes: "Cemetery",
                asNoTracking: false);

            if (plot == null)
            {
                return (null, new ValidationResponse("That burial plot could not be found."));
            }

            if (!plot.IsActive)
            {
                return (null, new ValidationResponse(
                    $"Plot {plot.PlotNumber} is deactivated and cannot be used."));
            }

            if (plot.Cemetery != null && !plot.Cemetery.IsActive)
            {
                return (null, new ValidationResponse(
                    $"{plot.Cemetery.Name} is deactivated and cannot take a burial."));
            }

            if (plotId != currentPlotId)
            {
                var alreadyUsed = await _context.BurialRecord
                    .DoesEntityExistAsync<BurialRecord>(br => br.BurialSiteId == plotId.Value);

                if (alreadyUsed)
                {
                    return (null, new ValidationResponse(
                        $"Plot {plot.PlotNumber} already holds a burial."));
                }
            }

            return (plot, new ValidationResponse());
        }

        /// <summary>
        /// Treats an empty GUID as no value, which is what an unselected dropdown posts.
        /// </summary>
        private static Guid? NormaliseId(Guid? id)
        {
            return id.HasValue && id.Value != Guid.Empty ? id : null;
        }

        /// <summary>
        /// Gets the signed-in user for the audit columns, or the system actor.
        /// </summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
