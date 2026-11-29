// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    15/06/2025 18:20 PM
// Purpose:         Defines the CemeteryController

#region Usings
using ForekBase.Application.Service;
using ForekBase.Application.Service.Burial;
using ForekBase.Application.Service.Community;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
#endregion

namespace ForekBase.Web.Controllers.Handlers.CemeteryHandler
{
    /// <summary>
    /// Controller for managing cemeteries and the burial configuration screen.
    /// </summary>
    public class CemeteryController : Controller
    {
        #region Fields

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary>
        private readonly ILogger<CemeteryController> _logger;

        /// <summary>
        /// Service for performing cemetery-related business logic.
        /// </summary>
        private readonly ICemeteryService _cemeteryService;

        /// <summary>
        /// Service for performing village-related business logic.
        /// </summary>
        private readonly IVillageService _villageService;

        /// <summary>
        /// Service for performing community-member related business logic.
        /// </summary>
        private readonly ICommunityMembersService _communityMembersService;

        /// <summary>
        /// Service for performing service-provider related business logic.
        /// </summary>
        private readonly IServiceProviderService _serviceProvider;

        /// <summary>
        /// Service for performing burial-plot related business logic.
        /// </summary>
        private readonly IBurialSiteService _burialSiteService;

        /// <summary>
        /// Service for performing death-report related business logic, for the metric tiles.
        /// </summary>
        private readonly IDeathReportService _deathReportService;

        /// <summary>
        /// Service for performing yard-burial approval business logic, for the pending count.
        /// </summary>
        private readonly IYardBurialApprovalService _approvalService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CemeteryController"/> class.
        /// </summary>
        /// <param name="cemeteryService">The service for managing cemetery data.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <param name="villageService">The village service.</param>
        /// <param name="communityMembersService">The community-members service.</param>
        /// <param name="serviceProvider">The service-provider service.</param>
        /// <param name="burialSiteService">The burial-plot service.</param>
        public CemeteryController(
            ICemeteryService cemeteryService,
            ILogger<CemeteryController> logger,
            IVillageService villageService,
            ICommunityMembersService communityMembersService,
            IServiceProviderService serviceProvider,
            IBurialSiteService burialSiteService,
            IDeathReportService deathReportService,
            IYardBurialApprovalService approvalService)
        {
            _cemeteryService = cemeteryService ?? throw new ArgumentNullException(nameof(cemeteryService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _villageService = villageService ?? throw new ArgumentNullException(nameof(villageService));
            _communityMembersService = communityMembersService ?? throw new ArgumentNullException(nameof(communityMembersService));
            _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
            _burialSiteService = burialSiteService ?? throw new ArgumentNullException(nameof(burialSiteService));
            _deathReportService = deathReportService ?? throw new ArgumentNullException(nameof(deathReportService));
            _approvalService = approvalService ?? throw new ArgumentNullException(nameof(approvalService));
        }

        /// <summary>
        /// Shows the burial configuration screen: cemeteries, plots and death reports.
        /// </summary>
        /// <returns>The configuration view with its dropdowns populated.</returns>
        [HttpGet]
        public async Task<IActionResult> ConfigureVillageBurials()
        {
            await PopulateSelectListsAsync();

            return View(new CemeteryViewModel { EstablishedDate = DateTime.Today });
        }

        /// <summary>
        /// Handles the HTTP POST request to register a new cemetery.
        /// </summary>
        /// <param name="cemeteryViewModel">The view model containing the cemetery details.</param>
        /// <returns>
        /// A redirect to the cemetery list on success, or the configuration screen carrying the
        /// reason it was refused.
        /// </returns>
        /// <remarks>
        /// <para>
        /// On success this used to <c>RedirectToAction(nameof(cemeteryViewModel))</c>.
        /// <c>nameof</c> on a parameter gives the string "cemeteryViewModel", so every
        /// successful registration redirected to <c>/Cemetery/cemeteryViewModel</c> and the
        /// clerk was shown a 404 with no indication the cemetery had in fact been saved.
        /// </para>
        /// <para>
        /// On failure it returned <c>View(cemeteryViewModel)</c>, looking for
        /// <c>Views/Cemetery/CreateCemetery.cshtml</c>, which does not exist — and it replaced
        /// the service's reason with a fixed "Error: Registration failed.", so the clerk was
        /// never told that the name was already taken.
        /// </para>
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCemetery(CemeteryViewModel cemeteryViewModel)
        {
            if (cemeteryViewModel == null)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelStateError() ?? "Please correct the highlighted fields.";

                await PopulateSelectListsAsync();
                return View(nameof(ConfigureVillageBurials), cemeteryViewModel);
            }

            try
            {
                var response = await _cemeteryService.AddCemeteryAsync(cemeteryViewModel);

                if (response.IsError)
                {
                    _logger.LogWarning(
                        "Refused cemetery {CemeteryName} for village {VillageId}: {Reason}",
                        cemeteryViewModel.Name,
                        cemeteryViewModel.VillageId,
                        response.ErrorDescription);

                    TempData["error"] = response.ErrorDescription;

                    await PopulateSelectListsAsync();
                    return View(nameof(ConfigureVillageBurials), cemeteryViewModel);
                }

                TempData["success"] = $"{cemeteryViewModel.Name} successfully registered.";

                return RedirectToAction(nameof(GetAllCemeteries));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a cemetery.");
                TempData["error"] = "An unexpected error occurred. Please try again.";

                await PopulateSelectListsAsync();
                return View(nameof(ConfigureVillageBurials), cemeteryViewModel);
            }
        }

        /// <summary>
        /// Lists the active cemeteries with their village and plot counts.
        /// </summary>
        /// <returns>A view listing the cemeteries.</returns>
        /// <remarks>
        /// The controller had one action, which only created cemeteries:
        /// <c>GetAllCemeterysAsync</c>, <c>GetCemeteryByIdAsync</c>, <c>UpdateCemeteryAsync</c>
        /// and <c>DeleteCemeteryAsync</c> were all unreachable from the application.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> GetAllCemeteries()
        {
            try
            {
                var cemeteries = await _cemeteryService.GetAllCemeterysAsync();

                return View(cemeteries);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve the cemeteries.");
                TempData["error"] = "An unexpected error occurred while retrieving cemeteries.";

                return View(Enumerable.Empty<CemeteryViewModel>());
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to deactivate a cemetery.
        /// </summary>
        /// <param name="id">The unique identifier of the cemetery to deactivate.</param>
        /// <returns>A redirect back to the cemetery list.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateCemetery(Guid id)
        {
            try
            {
                var response = await _cemeteryService.DeleteCemeteryAsync(
                    new CemeteryViewModel { Id = id });

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Cemetery deactivated. It will no longer be offered for burials.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while deactivating cemetery {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(GetAllCemeteries));
        }

        #region Helpers

        /// <summary>
        /// Fills the dropdowns the burial configuration screen needs.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Each list used to be followed by a <c>Guard.AgainstNull</c>. Every one of those
        /// services returns <c>Enumerable.Empty</c> rather than null, so the guards could not
        /// fire; what they would have done, had a service ever returned null, is throw an
        /// unhandled exception on a read-only screen.
        /// </para>
        /// <para>
        /// The member list came from <c>GetAllCommunityMembersAsync</c>, which loads every
        /// member with their address, qualification and contact rows to build one dropdown. It
        /// uses the projection built for selection instead, which reads four columns.
        /// </para>
        /// <para>
        /// The plot list offered every plot in the council including sold ones, newest plot
        /// number first, so a clerk could choose a plot that already held a burial and only
        /// learn of it when the unique index refused the save.
        /// </para>
        /// </remarks>
        private async Task PopulateSelectListsAsync()
        {
            var villages = await _villageService.GetAllVillagesAsync();
            var cemeteries = await _cemeteryService.GetAllCemeterysAsync();
            var members = await _communityMembersService.GetCommunityMembersForSelectAsync();
            var serviceProviders = await _serviceProvider.GetAllServiceProvidersAsync();
            var availablePlots = await _burialSiteService.GetAvailableBurialSitesAsync();

            var funeralParlours = serviceProviders
                .Where(sp => sp.ServiceProviderType == eServiceProviderType.Funerals);

            ViewBag.VillageId = CreateSelectList(
                villages,
                v => v.Id.ToString(),
                v => $"({v.Code}) - {v.Name}");

            ViewBag.CemeteryId = CreateSelectList(
                cemeteries,
                c => c.Id.ToString(),
                c => $"{c.Name} - {c.VillageName} ({c.PlotsAvailable} of {c.PlotsCreated} plots free)");

            ViewBag.CommunityMemberId = CreateSelectList(
                members,
                cm => cm.Id.ToString(),
                cm => cm.DisplayText);

            ViewBag.ServiceProvidersId = CreateSelectList(
                funeralParlours,
                sp => sp.Id.ToString(),
                sp => $"({sp.RegistrationNumber}) {sp.Name}");

            ViewBag.BurialSiteId = CreateSelectList(
                availablePlots,
                bs => bs.Id.ToString(),
                bs => bs.Price.HasValue
                    ? $"{bs.CemeteryName} - plot {bs.PlotNumber} ({bs.Section}) - R{bs.Price.Value:N2}"
                    : $"{bs.CemeteryName} - plot {bs.PlotNumber} ({bs.Section})");

            ViewBag.HasAvailablePlots = availablePlots.Any();

            // The three metric tiles on the screen read ViewBag.CemeteryCount,
            // ViewBag.BurialSiteCount and ViewBag.DeathReportCount, none of which anything set,
            // so all three read "--" on every visit. The last two are counted at the database.
            ViewBag.CemeteryCount = cemeteries.Count();
            ViewBag.BurialSiteCount = await _burialSiteService.GetBurialSiteCountAsync();
            ViewBag.DeathReportCount = await _deathReportService.GetDeathReportCountAsync();

            // The fourth tile reads ViewBag.YardBurialPending and showed "--" even after the
            // other three were filled, because nothing could count a workflow that did not
            // exist.
            ViewBag.YardBurialPending = await _approvalService.GetPendingCountAsync();
        }

        /// <summary>
        /// Builds a select list from a sequence, a value selector and a text selector.
        /// </summary>
        private static SelectList CreateSelectList<T>(
            IEnumerable<T> items,
            Func<T, string> valueSelector,
            Func<T, string> textSelector)
        {
            var selectListItems = (items ?? Enumerable.Empty<T>())
                .Select(item => new SelectListItem
                {
                    Value = valueSelector(item),
                    Text = textSelector(item),
                })
                .ToList();

            return new SelectList(selectListItems, "Value", "Text");
        }

        /// <summary>
        /// Gets the first model-state error message, so the reason survives a redirect.
        /// </summary>
        private string FirstModelStateError()
        {
            return ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
        }

        #endregion
    }
}
