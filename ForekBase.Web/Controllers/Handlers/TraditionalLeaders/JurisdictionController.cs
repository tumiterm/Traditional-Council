// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the JurisdictionController

#region Usings
using ForekBase.Application.Service;
using ForekBase.Application.Service.TraditionalLeaders;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels.TraditionalLeaders;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
#endregion

namespace ForekBase.Web.Controllers.Handlers.TraditionalLeaders
{
    /// <summary>
    /// Manages village subdivisions and the areas each headman is responsible for.
    /// </summary>
    /// <remarks>
    /// One controller over two services. Sections and jurisdictions are separate concerns in
    /// the domain — each has its own service, with its own rules — but to a clerk they are one
    /// screen: you divide a village, then say who covers each part. Splitting the screen in two
    /// would mean navigating between them to do one job.
    /// </remarks>
    public class JurisdictionController : Controller
    {
        #region Fields

        private readonly ILogger<JurisdictionController> _logger;
        private readonly IVillageSectionService _sectionService;
        private readonly IHeadmanJurisdictionService _jurisdictionService;
        private readonly IVillageService _villageService;
        private readonly IHeadsmenService _headsmenService;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="JurisdictionController"/> class.
        /// </summary>
        /// <param name="sectionService">The village subdivision service.</param>
        /// <param name="jurisdictionService">The headman jurisdiction service.</param>
        /// <param name="villageService">The village service, for the dropdowns.</param>
        /// <param name="headsmenService">The headmen service, for the dropdowns.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        public JurisdictionController(
            IVillageSectionService sectionService,
            IHeadmanJurisdictionService jurisdictionService,
            IVillageService villageService,
            IHeadsmenService headsmenService,
            ILogger<JurisdictionController> logger)
        {
            _sectionService = sectionService ?? throw new ArgumentNullException(nameof(sectionService));
            _jurisdictionService = jurisdictionService ?? throw new ArgumentNullException(nameof(jurisdictionService));
            _villageService = villageService ?? throw new ArgumentNullException(nameof(villageService));
            _headsmenService = headsmenService ?? throw new ArgumentNullException(nameof(headsmenService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Shows the sections and jurisdictions, optionally filtered to one village.
        /// </summary>
        /// <param name="villageId">The village to filter to, or null for all of them.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>The management view.</returns>
        [HttpGet]
        public async Task<IActionResult> Index(Guid? villageId, CancellationToken cancellationToken)
        {
            try
            {
                await PopulateListsAsync(villageId, cancellationToken);

                ViewData["VillageFilter"] = villageId;
                ViewData["Sections"] = (await _sectionService.GetSectionsAsync(villageId)).ToList();

                var jurisdictions = await _jurisdictionService.GetJurisdictionsAsync(
                    headsmanId: null,
                    villageId: villageId);

                return View(jurisdictions.ToList());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to open the jurisdiction screen.");
                TempData["error"] = "An unexpected error occurred while opening jurisdictions.";

                ViewData["Sections"] = new List<VillageSectionViewModel>();
                await PopulateListsAsync(villageId, cancellationToken);

                return View(new List<HeadmanJurisdictionViewModel>());
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to add a subdivision to a village.
        /// </summary>
        /// <param name="model">The section to add.</param>
        /// <returns>A redirect back to the jurisdiction screen.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSection(VillageSectionViewModel model)
        {
            if (model == null)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelStateError() ?? "Please correct the highlighted fields.";
                return RedirectToAction(nameof(Index), new { villageId = model.VillageId });
            }

            try
            {
                var response = await _sectionService.AddSectionAsync(model);

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = $"{model.SectionName} added.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a section.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(Index), new { villageId = model.VillageId });
        }

        /// <summary>
        /// Handles the HTTP POST request to deactivate a subdivision.
        /// </summary>
        /// <param name="id">The section identifier.</param>
        /// <param name="villageId">The village to return to.</param>
        /// <returns>A redirect back to the jurisdiction screen.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateSection(Guid id, Guid? villageId)
        {
            try
            {
                var response = await _sectionService.DeactivateSectionAsync(id);

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Section deactivated.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while deactivating section {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(Index), new { villageId });
        }

        /// <summary>
        /// Handles the HTTP POST request to give a headman responsibility for an area.
        /// </summary>
        /// <param name="model">The jurisdiction to record.</param>
        /// <returns>A redirect back to the jurisdiction screen.</returns>
        /// <remarks>
        /// Leaving the section blank assigns the whole village, which is the ordinary case for
        /// a village governed as one.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Assign(HeadmanJurisdictionViewModel model)
        {
            if (model == null)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = FirstModelStateError() ?? "Please correct the highlighted fields.";
                return RedirectToAction(nameof(Index), new { villageId = model.VillageId });
            }

            try
            {
                var response = await _jurisdictionService.AssignAsync(model);

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Jurisdiction assigned.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while assigning a jurisdiction.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(Index), new { villageId = model.VillageId });
        }

        /// <summary>
        /// Handles the HTTP POST request to end a jurisdiction.
        /// </summary>
        /// <param name="id">The jurisdiction identifier.</param>
        /// <param name="villageId">The village to return to.</param>
        /// <returns>A redirect back to the jurisdiction screen.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndJurisdiction(Guid id, Guid? villageId)
        {
            try
            {
                var response = await _jurisdictionService.EndAsync(id);

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription;
                }
                else
                {
                    TempData["success"] = "Jurisdiction ended.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while ending jurisdiction {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
            }

            return RedirectToAction(nameof(Index), new { villageId });
        }

        /// <summary>
        /// Returns the sections of a village as JSON, so the section dropdown can follow the
        /// village dropdown without a round trip through the whole screen.
        /// </summary>
        /// <param name="villageId">The village to look in.</param>
        /// <param name="cancellationToken">A token to observe while querying.</param>
        /// <returns>The village's sections.</returns>
        [HttpGet]
        public async Task<IActionResult> SectionsForVillage(Guid villageId, CancellationToken cancellationToken)
        {
            try
            {
                var sections = await _sectionService.GetSectionsForSelectAsync(villageId, cancellationToken);

                return Json(sections.Select(s => new { id = s.Id, text = s.DisplayText }));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve sections for village {VillageId}.", villageId);
                return Json(Array.Empty<object>());
            }
        }

        #region Helpers

        /// <summary>
        /// Fills the dropdowns the screen needs.
        /// </summary>
        private async Task PopulateListsAsync(Guid? villageId, CancellationToken cancellationToken)
        {
            var villages = await _villageService.GetVillagesForSelectAsync(cancellationToken);
            var headsmen = await _headsmenService.GetHeadsmanForSelectAsync(cancellationToken);

            ViewBag.Villages = villages
                .Select(v => new SelectListItem { Value = v.Id.ToString(), Text = v.DisplayText })
                .ToList();

            ViewBag.Headsmen = headsmen
                .Select(h => new SelectListItem { Value = h.Id.ToString(), Text = h.DisplayText })
                .ToList();

            ViewBag.SectionTypes = Enum.GetValues<eVillageSectionType>()
                .Select(t => new SelectListItem { Value = ((int)t).ToString(), Text = t.ToString() })
                .ToList();

            ViewBag.Sections = villageId.HasValue
                ? (await _sectionService.GetSectionsForSelectAsync(villageId.Value, cancellationToken))
                    .Select(s => new SelectListItem { Value = s.Id.ToString(), Text = s.DisplayText })
                    .ToList()
                : new List<SelectListItem>();
        }

        /// <summary>
        /// Gets the first model-state error message, so the reason survives the redirect.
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
