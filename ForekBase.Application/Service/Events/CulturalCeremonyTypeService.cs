// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CulturalCeremonyTypeService.

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Events;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Events;

using Microsoft.Extensions.Logging;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Events
{
    /// <summary>
    /// Maintains the kinds of ceremony a council's villages hold.
    /// </summary>
    /// <remarks>
    /// Read paths are projected rather than mapped. The AutoMapper profiles live in
    /// <c>ForekBase.Web</c>, so a service that maps cannot be read in a test that does not
    /// reference the web project - which is how three registers came to have read paths nobody
    /// had ever asserted. A projection is also the only way to count the events naming each
    /// ceremony in one query instead of one per row.
    /// </remarks>
    public class CulturalCeremonyTypeService : ICulturalCeremonyTypeService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<CulturalCeremonyTypeService> _logger;
        private readonly ICurrentUserContext _currentUser;
        private readonly ICouncilContext _councilContext;

        /// <summary>Recorded as the actor when no user is signed in.</summary>
        private const string SystemActor = "System";

        /// <summary>The refusal when the ceremony asked for is not this council's to see.</summary>
        private const string NoSuchCeremony =
            "That kind of ceremony could not be found.";

        /// <summary>
        /// The refusal when a confined user tries to change a ceremony that is everybody's.
        /// </summary>
        /// <remarks>
        /// Found by driving the screens: the clerk confined to one council retired a shared
        /// ceremony and it left every other council's picker too, and renaming one would have
        /// renamed it for all of them. A shared row is not this council's to change - only to
        /// use. Adding, renaming, retiring and removing a ceremony of their own is unaffected,
        /// which is what the table was for.
        /// </remarks>
        private const string SharedCeremonyNotYours =
            "That ceremony is shared with every council on this installation, so it cannot be "
            + "changed from here - renaming or retiring it would change it for all of them. "
            + "Ask an administrator, or add your council's own ceremony and use that.";
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CulturalCeremonyTypeService"/> class.
        /// </summary>
        /// <param name="context">The unit of work.</param>
        /// <param name="logger">The logger.</param>
        /// <param name="currentUser">The signed-in user, for the audit columns.</param>
        /// <param name="councilContext">
        /// The council the user is confined to, which decides whether a ceremony they add is
        /// their council's or every council's. Optional so that startup tasks and tests can
        /// construct the service without one.
        /// </param>
        public CulturalCeremonyTypeService(
            IUnitOfWork context,
            ILogger<CulturalCeremonyTypeService> logger,
            ICurrentUserContext currentUser,
            ICouncilContext councilContext = null)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _currentUser = currentUser;
            _councilContext = councilContext;
        }

        /// <summary>The signed-in user's name, or "System".</summary>
        private string GetActor()
        {
            var name = _currentUser?.Principal?.Identity?.Name;

            return string.IsNullOrWhiteSpace(name) ? SystemActor : name;
        }

        /// <summary>
        /// The council a ceremony added now belongs to.
        /// </summary>
        /// <remarks>
        /// A confined clerk adds a ceremony for their own council; an unconfined
        /// administrator adds one for every council in the tenant. This is the same decision
        /// the service provider register makes about a provider with no village, and it is the
        /// service's to make rather than the form's: a form that could post a council could
        /// put one council's ceremony in another council's picker.
        /// </remarks>
        private Guid? CouncilForNewRows()
            => _councilContext?.CurrentCouncilId;

        /// <summary>
        /// Whether the signed-in user may change this ceremony, as opposed to only use it.
        /// </summary>
        /// <param name="isShared">Whether the ceremony belongs to every council.</param>
        /// <remarks>
        /// One rule for renaming, retiring and removing, rather than three that could drift
        /// apart: a shared ceremony is changed by whoever administers the installation, and a
        /// council's own ceremony by that council. The council filter has already decided that
        /// the row is visible, so the only question left is whether it is this council's.
        /// </remarks>
        private bool MayChange(bool isShared)
            => !isShared || _councilContext?.IsCouncilScoped != true;

        /// <inheritdoc />
        public async Task<IEnumerable<CulturalCeremonyTypeViewModel>> GetAllCeremoniesAsync(
            CancellationToken cancellationToken = default)
        {
            try
            {
                var ceremonies = await _context.CulturalCeremonyTypes
                    .GetAllByAsync<CulturalCeremonyType, CulturalCeremonyTypeViewModel>(
                        selector: c => new CulturalCeremonyTypeViewModel
                        {
                            Id = c.Id,
                            Name = c.Name,
                            Description = c.Description,
                            DisplayOrder = c.DisplayOrder,
                            IsActive = c.IsActive,
                            IsSystem = c.IsSystem,
                            IsShared = c.TraditionalCouncilId == null,
                            EventCount = c.Events.Count,
                        },

                        sort: q => q.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name),
                        cancellationToken: cancellationToken);

                if (ceremonies == null)
                {
                    return new List<CulturalCeremonyTypeViewModel>();
                }

                // Answered here rather than in the projection: it depends on who is asking,
                // not on the row, and the screen uses it to decide which buttons to draw. The
                // service refuses the operation in any case - this only keeps the screen from
                // offering a button that cannot work.
                foreach (var ceremony in ceremonies)
                {
                    ceremony.CanManage = MayChange(ceremony.IsShared);
                }

                return ceremonies;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the ceremonies.");
                throw;
            }
        }

        /// <inheritdoc />
        public async Task<IEnumerable<SelectViewModel>> GetCeremoniesForSelectAsync(
            CancellationToken cancellationToken = default)
        {
            return await _context.CulturalCeremonyTypes
                .GetAllByAsync<CulturalCeremonyType, SelectViewModel>(
                    selector: c => new SelectViewModel
                    {
                        Id = c.Id,
                        DisplayText = c.Name,
                    },
                    filter: c => c.IsActive,
                    sort: q => q.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name),
                    cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Whether this council already lists a ceremony of this name.
        /// </summary>
        /// <param name="name">The name being taken.</param>
        /// <param name="excluding">A ceremony to leave out, when checking a rename.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// Retired ceremonies are left out, so a council can add back a ceremony it once
        /// retired. The lookup goes through the council filter, so the name is checked against
        /// the shared list and this council's own additions - not against another council's,
        /// which would let one council's choice of words block another's.
        /// </remarks>
        private async Task<bool> IsNameTakenAsync(
            string name, Guid? excluding, CancellationToken cancellationToken)
            => await _context.CulturalCeremonyTypes.DoesEntityExistAsync<CulturalCeremonyType>(
                c => c.IsActive
                    && c.Name == name
                    && (excluding == null || c.Id != excluding.Value),
                cancellationToken: cancellationToken);

        /// <inheritdoc />
        public async Task<ValidationResponse> AddCeremonyAsync(
            CulturalCeremonyTypeViewModel model,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstNull(model, nameof(model));

            var name = model.Name?.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ValidationResponse("A ceremony needs a name.");
            }

            if (await IsNameTakenAsync(name, excluding: null, cancellationToken))
            {
                return new ValidationResponse(
                    "Your council already lists a ceremony of that name.");
            }

            try
            {
                var actor = GetActor();
                var now = DateTime.UtcNow;
                var key = Guid.NewGuid();

                var ceremony = new CulturalCeremonyType
                {
                    Id = key,
                    Name = name,
                    Description = model.Description?.Trim(),
                    DisplayOrder = model.DisplayOrder,

                    // Not from the form. A ceremony somebody adds is not part of the standard
                    // list however the form describes it, and whose it is follows from who is
                    // adding it rather than from what was posted.
                    IsSystem = false,
                    TraditionalCouncilId = CouncilForNewRows(),

                    CreatedBy = actor,
                    CreatedOn = now,
                    ModifiedBy = actor,
                    ModifiedOn = now,
                    IsActive = true,
                };

                await _context.CulturalCeremonyTypes.CreateEntityAsync(
                    ceremony, cancellationToken: cancellationToken);

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    _logger.LogError("Failed to save the ceremony.");
                    return new ValidationResponse("Failed to save the ceremony.");
                }

                model.Id = key;

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the ceremony.");
                return new ValidationResponse("An error occurred while adding the ceremony.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> UpdateCeremonyAsync(
            CulturalCeremonyTypeViewModel model,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstNull(model, nameof(model));
            Guard.AgainstEmptyGuid(model.Id, nameof(model.Id));

            var name = model.Name?.Trim();

            if (string.IsNullOrWhiteSpace(name))
            {
                return new ValidationResponse("A ceremony needs a name.");
            }

            if (await IsNameTakenAsync(name, excluding: model.Id, cancellationToken))
            {
                return new ValidationResponse(
                    "Your council already lists a ceremony of that name.");
            }

            try
            {
                var ceremony = await _context.CulturalCeremonyTypes
                    .GetEntityAsync<CulturalCeremonyType>(
                        c => c.Id == model.Id,
                        asNoTracking: false,
                        cancellationToken: cancellationToken);

                if (ceremony == null)
                {
                    return new ValidationResponse(NoSuchCeremony);
                }

                if (!MayChange(ceremony.TraditionalCouncilId == null))
                {
                    return new ValidationResponse(SharedCeremonyNotYours);
                }

                // Three fields, and the standing is not among them: taking a ceremony out of
                // use is SetCeremonyStandingAsync's job, so that an edit cannot retire a
                // ceremony as a side effect of correcting its spelling. A system ceremony can
                // be renamed - a council knows its ceremonies by its own names - but IsSystem,
                // the council and the legacy ordinal are not the form's to change.
                ceremony.Name = name;
                ceremony.Description = model.Description?.Trim();
                ceremony.DisplayOrder = model.DisplayOrder;
                ceremony.ModifiedBy = GetActor();
                ceremony.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("Failed to save the ceremony.");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the ceremony.");
                return new ValidationResponse("An error occurred while updating the ceremony.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> SetCeremonyStandingAsync(
            Guid id,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var ceremony = await _context.CulturalCeremonyTypes
                    .GetEntityAsync<CulturalCeremonyType>(
                        c => c.Id == id,
                        asNoTracking: false,
                        cancellationToken: cancellationToken);

                if (ceremony == null)
                {
                    return new ValidationResponse(NoSuchCeremony);
                }

                if (!MayChange(ceremony.TraditionalCouncilId == null))
                {
                    return new ValidationResponse(SharedCeremonyNotYours);
                }

                if (ceremony.IsActive == isActive)
                {
                    return new ValidationResponse(
                        isActive
                            ? "That ceremony is already in use."
                            : "That ceremony has already been retired.");
                }

                // Putting a ceremony back can collide with one added in the meantime, and the
                // unique index would throw rather than explain. Checked here so the clerk is
                // told which name is in the way.
                if (isActive
                    && await IsNameTakenAsync(ceremony.Name, excluding: id, cancellationToken))
                {
                    return new ValidationResponse(
                        "Your council already lists a ceremony of that name. Rename one of "
                        + "them before putting this one back.");
                }

                ceremony.IsActive = isActive;
                ceremony.ModifiedBy = GetActor();
                ceremony.ModifiedOn = DateTime.UtcNow;

                var saveResult = await _context.SaveChangesAsync();

                if (saveResult.IsError)
                {
                    return new ValidationResponse("Failed to save the ceremony.");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while changing the ceremony's standing.");
                return new ValidationResponse(
                    "An error occurred while changing the ceremony's standing.");
            }
        }

        /// <inheritdoc />
        public async Task<ValidationResponse> DeleteCeremonyAsync(
            Guid id,
            CancellationToken cancellationToken = default)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var ceremony = await _context.CulturalCeremonyTypes
                    .GetEntityAsync<CulturalCeremonyType>(
                        c => c.Id == id,
                        asNoTracking: false,
                        cancellationToken: cancellationToken);

                if (ceremony == null)
                {
                    return new ValidationResponse(NoSuchCeremony);
                }

                // Checked before the standard-list refusal, because its advice depends on it:
                // telling a confined clerk to "retire it instead" is wrong for a shared row,
                // where retiring would take it out of every other council's picker too.
                if (!MayChange(ceremony.TraditionalCouncilId == null))
                {
                    return new ValidationResponse(SharedCeremonyNotYours);
                }

                if (ceremony.IsSystem)
                {
                    return new ValidationResponse(
                        "That ceremony is part of the standard list and cannot be removed. "
                        + "Retire it instead, and the events that name it stay readable.");
                }

                var events = await _context.CulturalEvents.CountAsync<CulturalEvent>(
                    e => e.CeremonyTypeId == id,
                    cancellationToken: cancellationToken);

                if (events > 0)
                {
                    return new ValidationResponse(
                        $"{events} event(s) name that ceremony, so it cannot be removed. "
                        + "Retire it instead: it stops being offered and the events that were "
                        + "held stay readable.");
                }

                // The repository commits this one itself, and it is a real removal: the
                // repository is constructed with soft delete off, because the base class's
                // soft-delete branch has the line that clears IsActive commented out and so
                // reports success having changed nothing. Retiring is the separate operation
                // above, which writes IsActive itself.
                await _context.CulturalCeremonyTypes.DeleteEntityAsync(
                    ceremony, cancellationToken: cancellationToken);

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while removing the ceremony.");
                return new ValidationResponse("An error occurred while removing the ceremony.");
            }
        }
    }
}
