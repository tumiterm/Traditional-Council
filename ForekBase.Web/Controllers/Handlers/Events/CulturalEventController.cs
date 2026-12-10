// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    16/07/2025 16:18 PM
// Purpose:         Defines the CulturalEventController

#region Usings
using ForekBase.Application.Service;
using ForekBase.Application.Service.Events;
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Application.Service.TraditionalLeaders;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Events;
using ForekBase.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Threading;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Events
{
    /// <summary>
    /// Controller for the cultural events register.
    /// </summary>
    public class CulturalEventController : Controller
    {
        #region Fields

        private readonly ICulturalEventService _culturalEventService;
        private readonly ILogger<CulturalEventController> _logger;
        private readonly IHeadsmenService _headsmenService;
        private readonly IWardService _wardService;
        private readonly IMunicipalityService _municipalityService;
        private readonly IVillageService _villageService;
        private readonly ITraditionalCouncilService _traditionalCouncilService;
        private readonly ICulturalCeremonyTypeService _ceremonyTypeService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CulturalEventController"/> class.
        /// </summary>
        /// <param name="culturalEventService">The cultural events register.</param>
        /// <param name="headsmenService">The headsmen operations service.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <param name="wardService">The ward operations service.</param>
        /// <param name="municipalityService">The municipality operations service.</param>
        /// <param name="villageService">The village operations service.</param>
        /// <param name="traditionalCouncilService">The traditional council operations service.</param>
        /// <param name="ceremonyTypeService">The kinds of ceremony this council holds.</param>
        public CulturalEventController(
            ICulturalEventService culturalEventService,
            IHeadsmenService headsmenService,
            ILogger<CulturalEventController> logger,
            IWardService wardService,
            IMunicipalityService municipalityService,
            IVillageService villageService,
            ITraditionalCouncilService traditionalCouncilService,
            ICulturalCeremonyTypeService ceremonyTypeService)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _culturalEventService = culturalEventService ?? throw new ArgumentNullException(nameof(culturalEventService));
            _headsmenService = headsmenService ?? throw new ArgumentNullException(nameof(headsmenService));
            _wardService = wardService ?? throw new ArgumentNullException(nameof(wardService));
            _municipalityService = municipalityService ?? throw new ArgumentNullException(nameof(municipalityService));
            _villageService = villageService ?? throw new ArgumentNullException(nameof(villageService));
            _traditionalCouncilService = traditionalCouncilService ?? throw new ArgumentNullException(nameof(traditionalCouncilService));
            _ceremonyTypeService = ceremonyTypeService ?? throw new ArgumentNullException(nameof(ceremonyTypeService));
        }

        /// <summary>
        /// Shows the form for registering an event, with its pickers filled.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        public async Task<IActionResult> Manage(CancellationToken cancellationToken)
        {
            try
            {
                var model = new ManageSelectViewModel
                {
                    Headsmen = await GetSelectListAsync(_headsmenService.GetHeadsmanForSelectAsync(cancellationToken)),
                    Wards = await GetSelectListAsync(_wardService.GetWardsForSelectAsync(cancellationToken)),
                    Municipalities = await GetSelectListAsync(_municipalityService.GetMunicipalitiesForSelectAsync(cancellationToken)),
                    Village = await GetSelectListAsync(_villageService.GetVillagesForSelectAsync(cancellationToken)),
                    TraditionalCouncil = await GetSelectListAsync(_traditionalCouncilService.GetTraditionalCouncilsForSelectAsync(cancellationToken)),
                    CeremonyTypes = await GetSelectListAsync(_ceremonyTypeService.GetCeremoniesForSelectAsync(cancellationToken)),
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while preparing Manage view data.");
                return View("Error");
            }
        }

        /// <summary>
        /// Registers a new cultural event.
        /// </summary>
        /// <param name="culturalEventViewModel">The event to register.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// Both outcomes used to redirect to <see cref="Manage"/>, which meant a clerk who had
        /// just registered an event was sent back to the blank form rather than to the register
        /// where the event now is. Success goes to the register.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCulturalEvent(
            CulturalEventViewModel culturalEventViewModel,
            CancellationToken cancellationToken)
        {
            try
            {
                // A posted value the model binder cannot read - a ceremony type of "9999", a
                // date of "yesterday" - arrives as the type's default, so a check inside the
                // service never sees what was sent. This is the only place that can tell.
                if (!ModelState.IsValid)
                {
                    _logger.LogInformation("Event registration refused: the form could not be read.");
                    TempData["error"] = "Some of what was entered could not be read. Check the form and try again.";
                    return RedirectToAction(nameof(Manage));
                }

                var response = await _culturalEventService.AddCulturalEventAsync(
                    culturalEventViewModel,
                    cancellationToken);

                if (response.IsError)
                {
                    _logger.LogInformation("Failed to add event: {ErrorMessage}", response.Message);
                    TempData["error"] = response.Message;
                    return RedirectToAction(nameof(Manage));
                }

                TempData["success"] = "Cultural event successfully added.";
                return RedirectToAction(nameof(CulturalEvents));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while registering a cultural event.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(Manage));
            }
        }

        /// <summary>
        /// Corrects a registered event.
        /// </summary>
        /// <param name="culturalEventViewModel">The event, with its corrections.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// The second parameter this used to take was an <c>EventPartialViewModel</c> bound off
        /// the same form as the first. It existed because the service mapped the stored row onto
        /// the view model and destroyed it, so the fields had to be read a second time; with the
        /// mapping fixed there is nothing for it to do.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCulturalEvent(
            CulturalEventViewModel culturalEventViewModel,
            CancellationToken cancellationToken)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    _logger.LogInformation("Event update refused: the form could not be read.");
                    TempData["error"] = "Some of what was entered could not be read. Check the form and try again.";
                    return RedirectToAction(nameof(CulturalEvents));
                }

                var response = await _culturalEventService.UpdateCulturalEventAsync(
                    culturalEventViewModel,
                    cancellationToken);

                if (response.IsError)
                {
                    _logger.LogInformation("Failed to update cultural event: {ErrorMessage}", response.Message);

                    // The reason, not "Error: Update failed." Every refusal this service
                    // produces says something the clerk can act on - a village that is not
                    // theirs, dates the wrong way round, a clash in the same village.
                    TempData["error"] = response.Message;
                    return RedirectToAction(nameof(CulturalEvents));
                }

                TempData["success"] = "Cultural event successfully updated.";
                return RedirectToAction(nameof(CulturalEvents));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while updating a cultural event.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(CulturalEvents));
            }
        }

        /// <summary>
        /// Moves an event to another status.
        /// </summary>
        /// <param name="id">The event.</param>
        /// <param name="status">Where the event now stands.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// Answers the register's status control directly rather than redirecting, so the page
        /// can put the chip back where it was when the change is refused.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetEventStatus(
            Guid id,
            eEventStatus status,
            CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid)
            {
                _logger.LogInformation("Status change refused: the posted status could not be read.");
                return BadRequest("That is not an event status.");
            }

            var response = await _culturalEventService.SetEventStatusAsync(id, status, cancellationToken);

            if (response.IsError)
            {
                return BadRequest(response.Message);
            }

            return Ok();
        }

        /// <summary>
        /// Withdraws an event from the register.
        /// </summary>
        /// <param name="id">The event to withdraw.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// There was no action for this at all: the service had a delete method and nothing on
        /// the web could reach it, so an event registered in error stayed on the register.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCulturalEvent(Guid id, CancellationToken cancellationToken)
        {
            try
            {
                var response = await _culturalEventService.DeleteCulturalEventAsync(
                    new CulturalEventViewModel { Id = id },
                    cancellationToken);

                if (response.IsError)
                {
                    TempData["error"] = response.Message;
                }
                else
                {
                    TempData["success"] = "Cultural event withdrawn.";
                }

                return RedirectToAction(nameof(CulturalEvents));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while withdrawing a cultural event.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(CulturalEvents));
            }
        }

        /// <summary>
        /// Shows the cultural events register.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        [HttpGet]
        public async Task<IActionResult> CulturalEvents(CancellationToken cancellationToken)
        {
            try
            {
                await PopulateSelectListsAsync(cancellationToken);

                var events = await _culturalEventService.GetAllCulturalEventsAsync(cancellationToken);

                return View(events);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all cultural events.");
                TempData["error"] = "An unexpected error occurred while retrieving cultural events.";
                return View(Enumerable.Empty<CulturalEventViewModel>());
            }
        }

        #region Private

        /// <summary>
        /// Fills the pickers the register's edit form needs.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <remarks>
        /// The register's edit form posts the whole event, so it has to be able to show the
        /// village, headsman and ward it already has - and offer the others this user may use.
        /// All three lists come through the council query filter, so a confined clerk is only
        /// ever offered their own council's.
        /// </remarks>
        private async Task PopulateSelectListsAsync(CancellationToken cancellationToken)
        {
            ViewBag.VillageId = new SelectList(
                await GetSelectListAsync(_villageService.GetVillagesForSelectAsync(cancellationToken)),
                "Value",
                "Text");

            ViewBag.HeadsmanId = new SelectList(
                await GetSelectListAsync(_headsmenService.GetHeadsmanForSelectAsync(cancellationToken)),
                "Value",
                "Text");

            ViewBag.WardId = new SelectList(
                await GetSelectListAsync(_wardService.GetWardsForSelectAsync(cancellationToken)),
                "Value",
                "Text");

            // The ceremonies this council holds. Only the ones still in use are offered; an
            // event already naming a retired ceremony keeps it, and the service lets that
            // event be corrected without forcing a different ceremony onto it.
            ViewBag.CeremonyTypeId = new SelectList(
                await GetSelectListAsync(_ceremonyTypeService.GetCeremoniesForSelectAsync(cancellationToken)),
                "Value",
                "Text");
        }

        /// <summary>
        /// Turns a list of selection values into list items for a dropdown.
        /// </summary>
        /// <param name="selectDtoTask">The selection values.</param>
        private static async Task<IEnumerable<SelectListItem>> GetSelectListAsync(
            Task<IEnumerable<SelectViewModel>> selectDtoTask)
        {
            var items = await selectDtoTask;

            return items.Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.DisplayText
            });
        }

        #endregion
    }
}
