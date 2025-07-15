// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    18/04/2025 10:25 PM
// Purpose:         Defines the FamilyController

#region Usings
using ForekBase.Application.Service;
using ForekBase.Application.Service.Fam;
using ForekBase.Domain.Entities.ViewModels.Family;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
#endregion

namespace ForekBase.Web.Controllers.Handlers.FamilyHandler

{
    /// <summary>
    /// Controller responsible for handling family-related operations,
    /// including creating families, searching, and retrieving families by village.
    /// </summary>
    public class FamilyController : Controller
    {
        #region Private Fields
        private readonly IFamilyService _familyService;
        private readonly IVillageService _villageService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<FamilyController> _logger;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="FamilyController"/> class.
        /// </summary>
        /// <param name="familyService">Service for managing family-related operations.</param>
        /// <param name="contextAccessor">Provides access to the current HTTP context.</param>
        /// <param name="logger">Logger instance for logging family controller events.</param>
        /// <param name="villageService">Service for retrieving and managing village-related data.</param>
        public FamilyController(IFamilyService familyService, IHttpContextAccessor contextAccessor, ILogger<FamilyController> logger, IVillageService villageService)
        {
            _familyService = familyService;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _villageService = villageService;
        }

        /// <summary>
        /// Creates a new family record in a specific village.
        /// </summary>
        /// <param name="model">The family view model containing family details.</param>
        /// <returns>
        /// An <see cref="IActionResult"/> that represents the result of the create operation.
        /// Redirects to the list of village families if successful; otherwise, returns the view with error messages.
        /// </returns> 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVillageFamily(FamilyViewModel model)
        {
            if (model == null)
            {
                _logger.LogError("CreateVillageFamily method received a null model.");

                return BadRequest(new { Error = "Invalid family data." });
            }

            if (!ModelState.IsValid)
            {
                _logger.LogError("Validation failed for family registration.");

                TempData["error"] = "Error: Validation Error";

                return View(model);
            }

            var response = await _familyService.AddFamilyAsync(model);

            if (response.IsError)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogError("Validation failed for family registration. Errors: {Errors}", string.Join(", ", errors));
                TempData["error"] = "Error: Validation Error";
                return View(model);
            }

            TempData["success"] = "Family registered successfully!";

            return RedirectToAction(nameof(GetVillageFamilies), new { villageId = model.VillageId });

        }

        /// <summary>
        /// Displays the search view for locating a family across villages.
        /// </summary>
        /// <returns>
        /// An <see cref="IActionResult"/> that renders the search form for families,
        /// including a list of all available villages for selection.
        /// </returns>
        [HttpGet]
        public async Task<IActionResult> SearchFamily()
        {
            var villages = await _villageService.GetAllVillagesAsync();

            var villageList = villages.Select(v => new SelectListItem
            {
                Value = v.Id.ToString(),
                Text = $"{v.Name} - {v.Province}"
            });

            ViewBag.VillageId = new SelectList(villageList, "Value", "Text");

            return View();
        }

        /// <summary>
        /// Retrieves a list of families for a specified village and optional family identifier.
        /// </summary>
        /// <param name="villageId">The ID of the village to filter families by.</param>
        /// <param name="familyIdentifier">An optional identifier to further filter the family list.</param>
        /// <returns>
        /// An <see cref="IActionResult"/> that renders the view displaying the filtered list of families.
        /// </returns>
        [HttpGet]
        public async Task<IActionResult> GetVillageFamilies(Guid villageId, string? familyIdentifier)
        {
            var families = await _familyService.GetFamiliesAsync(villageId == Guid.Empty ? null : villageId, string.IsNullOrWhiteSpace(familyIdentifier) ? null : familyIdentifier.Trim());

            var model = families?.ToList() ?? new List<FamilyViewModel>();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> GetFamilyDetails(Guid familyId)
        {
            if(familyId == Guid.Empty)
            {
                throw new ArgumentNullException(nameof(familyId));
            }

            var family = await _familyService.GetFamilyAsync(familyId);

            return View(family);
        }
        
    }
}
