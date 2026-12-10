// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CulturalCeremonyTypeController

#region Usings
using ForekBase.Application.Service.Events;
using ForekBase.Domain.Entities.ViewModels.Events;

using Microsoft.AspNetCore.Mvc;

using System.Threading;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Events
{
    /// <summary>
    /// The screen on which a council maintains the ceremonies it holds.
    /// </summary>
    /// <remarks>
    /// Without this screen the table behind it would be an enum with a slower lookup - the
    /// argument the council positions screen records, and the reason that one was built at the
    /// same time as its table. A council adds the ceremonies it holds, retires the ones it does
    /// not, and names them as its own people name them.
    /// </remarks>
    public class CulturalCeremonyTypeController : Controller
    {
        #region Fields
        private readonly ICulturalCeremonyTypeService _ceremonyTypeService;
        private readonly ILogger<CulturalCeremonyTypeController> _logger;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CulturalCeremonyTypeController"/> class.
        /// </summary>
        /// <param name="ceremonyTypeService">The ceremonies register.</param>
        /// <param name="logger">The logger.</param>
        public CulturalCeremonyTypeController(
            ICulturalCeremonyTypeService ceremonyTypeService,
            ILogger<CulturalCeremonyTypeController> logger)
        {
            _ceremonyTypeService = ceremonyTypeService
                ?? throw new ArgumentNullException(nameof(ceremonyTypeService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Shows the ceremonies this council holds.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        [HttpGet]
        public async Task<IActionResult> Ceremonies(CancellationToken cancellationToken)
        {
            try
            {
                var ceremonies = await _ceremonyTypeService.GetAllCeremoniesAsync(cancellationToken);

                return View(ceremonies);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve the ceremonies.");
                TempData["error"] = "An unexpected error occurred while retrieving the ceremonies.";

                return View(Enumerable.Empty<CulturalCeremonyTypeViewModel>());
            }
        }

        /// <summary>
        /// Adds a ceremony to this council's list.
        /// </summary>
        /// <param name="model">The ceremony to add.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCeremony(
            CulturalCeremonyTypeViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = "A ceremony needs a name of no more than 150 characters.";

                return RedirectToAction(nameof(Ceremonies));
            }

            var response = await _ceremonyTypeService.AddCeremonyAsync(model, cancellationToken);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
            }
            else
            {
                TempData["success"] = $"{model.Name} was added to your ceremonies.";
            }

            return RedirectToAction(nameof(Ceremonies));
        }

        /// <summary>
        /// Corrects a ceremony's name, description or place in the list.
        /// </summary>
        /// <param name="model">The ceremony as corrected.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCeremony(
            CulturalCeremonyTypeViewModel model,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                TempData["error"] = "A ceremony needs a name of no more than 150 characters.";

                return RedirectToAction(nameof(Ceremonies));
            }

            var response = await _ceremonyTypeService.UpdateCeremonyAsync(model, cancellationToken);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
            }
            else
            {
                TempData["success"] = $"{model.Name} was updated.";
            }

            return RedirectToAction(nameof(Ceremonies));
        }

        /// <summary>
        /// Takes a ceremony out of use, or puts it back.
        /// </summary>
        /// <param name="id">The ceremony.</param>
        /// <param name="isActive">Whether it should be offered on the event form.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// <paramref name="isActive"/> is a <see cref="bool"/> rather than a string, so there
        /// is nothing here for an implicit <c>[Required]</c> to refuse - the trap that made
        /// approving an initiation school impossible until this module was gone through.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetCeremonyStanding(
            Guid id,
            bool isActive,
            CancellationToken cancellationToken)
        {
            if (id == Guid.Empty)
            {
                TempData["error"] = "That kind of ceremony could not be found.";

                return RedirectToAction(nameof(Ceremonies));
            }

            var response = await _ceremonyTypeService.SetCeremonyStandingAsync(
                id, isActive, cancellationToken);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
            }
            else
            {
                TempData["success"] = isActive
                    ? "That ceremony is offered again."
                    : "That ceremony was retired. The events that name it are unchanged.";
            }

            return RedirectToAction(nameof(Ceremonies));
        }

        /// <summary>
        /// Removes a ceremony this council added and no event names.
        /// </summary>
        /// <param name="id">The ceremony.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCeremony(Guid id, CancellationToken cancellationToken)
        {
            if (id == Guid.Empty)
            {
                TempData["error"] = "That kind of ceremony could not be found.";

                return RedirectToAction(nameof(Ceremonies));
            }

            var response = await _ceremonyTypeService.DeleteCeremonyAsync(id, cancellationToken);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
            }
            else
            {
                TempData["success"] = "That ceremony was removed.";
            }

            return RedirectToAction(nameof(Ceremonies));
        }
    }
}
