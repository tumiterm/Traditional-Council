// <copyright file="YardBurialApprovalService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Purpose:         Defines the YardBurialApprovalService.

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
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Burial
{
    /// <summary>
    /// Handles requests to bury outside a council cemetery, and the decisions on them.
    /// </summary>
    /// <remarks>
    /// The request itself is raised by <c>DeathReportService</c>, inside the same save as the
    /// death report, so a burial outside a cemetery cannot be recorded without one. This
    /// service is the decision side: listing what is pending, and approving or rejecting it.
    /// </remarks>
    public class YardBurialApprovalService : IYardBurialApprovalService
    {
        #region Private Fields

        /// <summary>Actor recorded when no user is signed in.</summary>
        private const string SystemActor = "System";

        /// <summary>
        /// Everything the approval screens read: the death, the deceased, their village and
        /// the burial that was asked for.
        /// </summary>
        private const string ApprovalIncludes =
            "DeathReport,DeathReport.CommunityMember,DeathReport.CommunityMember.Village,"
            + "DeathReport.BurialRecord";

        private readonly IUnitOfWork _context;
        private readonly ILogger<YardBurialApprovalService> _logger;
        private readonly ICurrentUserContext _currentUser;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="YardBurialApprovalService"/> class.
        /// </summary>
        /// <param name="context">The unit of work.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="currentUser">The signed-in user, recorded as the decision-maker.</param>
        public YardBurialApprovalService(
            IUnitOfWork context,
            ILogger<YardBurialApprovalService> logger,
            ICurrentUserContext currentUser)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
        }

        /// <inheritdoc />
        /// <remarks>
        /// Pending first, then by the planned burial date: a request for a burial on Saturday
        /// matters more than one for a burial next month, and the whole point of the queue is
        /// to be worked before the funeral.
        /// </remarks>
        public async Task<IEnumerable<YardBurialApprovalViewModel>> GetApprovalsAsync(
            eYardBurialApprovalStatus? status = null)
        {
            try
            {
                var approvals = await _context.YardBurialApproval.GetAllAsync<YardBurialApproval>(
                    filter: a => a.IsActive
                        && (status == null || a.ApprovalStatus == status.Value),
                    includes: ApprovalIncludes);

                if (approvals == null || approvals.Count == 0)
                {
                    return Enumerable.Empty<YardBurialApprovalViewModel>();
                }

                // Sorted here rather than in SQL: the burial date lives on the burial record,
                // one table further down, and ordering across that in the query would force the
                // sort into a join the filter does not need.
                return approvals
                    .Select(ToViewModel)
                    .OrderBy(a => a.ApprovalStatus == eYardBurialApprovalStatus.Pending ? 0 : 1)
                    .ThenBy(a => a.BurialDate == default ? DateTime.MaxValue : a.BurialDate)
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving yard burial requests.");
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<YardBurialApprovalViewModel> GetApprovalByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                return null;
            }

            try
            {
                var approval = await _context.YardBurialApproval.GetEntityAsync<YardBurialApproval>(
                    a => a.Id == id,
                    includes: ApprovalIncludes);

                return approval == null ? null : ToViewModel(approval);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving yard burial request {ApprovalId}.", id);
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<YardBurialApprovalViewModel> GetApprovalByDeathReportIdAsync(Guid deathReportId)
        {
            if (deathReportId == Guid.Empty)
            {
                return null;
            }

            try
            {
                var approval = await _context.YardBurialApproval.GetEntityAsync<YardBurialApproval>(
                    a => a.DeathReportId == deathReportId && a.IsActive,
                    includes: ApprovalIncludes);

                return approval == null ? null : ToViewModel(approval);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "An error occurred while retrieving the yard burial request for death report {DeathReportId}.",
                    deathReportId);

                throw;
            }
        }

        /// <inheritdoc />
        public Task<ValidationResponse> ApproveAsync(Guid id, string comments)
        {
            return DecideAsync(id, eYardBurialApprovalStatus.Approved, comments);
        }

        /// <inheritdoc />
        public Task<ValidationResponse> RejectAsync(Guid id, string comments)
        {
            return DecideAsync(id, eYardBurialApprovalStatus.Rejected, comments);
        }

        /// <inheritdoc />
        public async Task<int> GetPendingCountAsync()
        {
            try
            {
                return await _context.YardBurialApproval.CountAsync<YardBurialApproval>(
                    a => a.IsActive && a.ApprovalStatus == eYardBurialApprovalStatus.Pending);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while counting pending yard burial requests.");
                return 0;
            }
        }

        #region Helpers

        /// <summary>
        /// Records a decision on a pending request.
        /// </summary>
        /// <param name="id">The request identifier.</param>
        /// <param name="decision">Approved or Rejected.</param>
        /// <param name="comments">The decision-maker's note.</param>
        /// <returns>The outcome of the decision.</returns>
        /// <remarks>
        /// <para>
        /// A decision is only taken from <see cref="eYardBurialApprovalStatus.Pending"/>. An
        /// approval already decided is a compliance record, so it is not quietly overwritten;
        /// reversing one is a separate thing the council has not asked for and the enum has no
        /// state for.
        /// </para>
        /// <para>
        /// Saved through the unit of work, not through <c>YardBurialApprovalRepository.Update</c>
        /// — that method calls <c>SaveChangesAsync</c> itself, which would commit whatever else
        /// happened to be tracked on the same context.
        /// </para>
        /// </remarks>
        private async Task<ValidationResponse> DecideAsync(
            Guid id,
            eYardBurialApprovalStatus decision,
            string comments)
        {
            if (id == Guid.Empty)
            {
                return new ValidationResponse("A yard burial request identifier is required.");
            }

            var note = comments?.Trim();

            if (decision == eYardBurialApprovalStatus.Rejected && string.IsNullOrWhiteSpace(note))
            {
                return new ValidationResponse(
                    "A reason is required when a yard burial request is rejected.");
            }

            if (note != null && note.Length > 800)
            {
                return new ValidationResponse("A decision note cannot be longer than 800 characters.");
            }

            try
            {
                var approval = await _context.YardBurialApproval.GetEntityAsync<YardBurialApproval>(
                    a => a.Id == id,
                    asNoTracking: false);

                if (approval == null)
                {
                    return new ValidationResponse("That yard burial request could not be found.");
                }

                if (!approval.IsActive)
                {
                    return new ValidationResponse(
                        "That yard burial request belongs to a withdrawn death report.");
                }

                if (approval.ApprovalStatus != eYardBurialApprovalStatus.Pending)
                {
                    return new ValidationResponse(
                        $"That request was already {approval.ApprovalStatus.ToString().ToLowerInvariant()}"
                        + $" by {approval.ProcessedBy ?? "an earlier decision"}.");
                }

                var actor = GetActor();
                var timestamp = DateTime.UtcNow;

                approval.ApprovalStatus = decision;
                approval.Comments = note;
                approval.ProcessedBy = actor;
                approval.ProcessedDate = timestamp;
                approval.ModifiedBy = actor;
                approval.ModifiedOn = timestamp;

                await _context.YardBurialApproval.UpdateEntityAsync(approval);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("The decision could not be saved.");
                }

                _logger.LogInformation(
                    "Yard burial request {ApprovalId} for death report {DeathReportId} was {Decision} by {Actor}.",
                    approval.Id,
                    approval.DeathReportId,
                    decision,
                    actor);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deciding yard burial request {ApprovalId}.", id);
                return new ValidationResponse("An error occurred while recording the decision.");
            }
        }

        /// <summary>
        /// Flattens an approval and the death behind it onto the view model.
        /// </summary>
        /// <remarks>
        /// Hand-mapped rather than put through AutoMapper. The interesting fields are three
        /// navigations deep and every one of them is optional, so the null handling is the
        /// whole job.
        /// </remarks>
        private static YardBurialApprovalViewModel ToViewModel(YardBurialApproval approval)
        {
            var report = approval.DeathReport;
            var member = report?.CommunityMember;
            var record = report?.BurialRecord;

            return new YardBurialApprovalViewModel
            {
                Id = approval.Id,
                DeathReportId = approval.DeathReportId,
                ApprovalStatus = approval.ApprovalStatus,
                RequestReason = approval.RequestReason,
                Comments = approval.Comments,
                ProcessedBy = approval.ProcessedBy,
                ProcessedDate = approval.ProcessedDate,
                CreatedOn = approval.CreatedOn,
                CommunityMemberId = report?.CommunityMemberId ?? Guid.Empty,
                DeceasedName = member == null ? null : PersonValidation.ToDisplayName(member),
                IDNumber = member?.IDNumber,
                VillageName = member?.Village?.Name,
                DateOfDeath = report?.DateOfDeath ?? default,
                BurialDate = record?.BurialDate ?? default,
                BurialPreference = record?.BurialPreference ?? default,
            };
        }

        /// <summary>
        /// Gets the signed-in user, recorded as the decision-maker, or the system actor.
        /// </summary>
        private string GetActor()
        {
            var name = _currentUser.Principal?.Identity?.Name;
            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        #endregion
    }
}
