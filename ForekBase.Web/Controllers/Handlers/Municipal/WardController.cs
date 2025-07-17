// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 12:46 PM
// Purpose:         Defines the WardController Class

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Service.Municipal;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Municipal
{
    /// <summary>
    /// Controller responsible for handling actions related to Municipal Wards.
    /// </summary>
    public class WardController : Controller
    {
        #region Private Fields

        /// <summary>
        /// Service for handling Ward-related business logic.
        /// </summary>
        private readonly IWardService _wardService;

        /// <summary>
        /// Provides access to the current HTTP context.
        /// </summary>
        private readonly IHttpContextAccessor _contextAccessor;

        /// <summary>
        /// Logger instance for logging information and errors related to the WardController.
        /// </summary>
        private readonly ILogger<WardController> _logger;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="WardController"/> class.
        /// </summary>
        /// <param name="wardService">Service for handling Ward operations.</param>
        /// <param name="contextAccessor">Provides access to the current HTTP context.</param>
        /// <param name="logger">Logger for recording application activity.</param>
        public WardController(IWardService wardService, IHttpContextAccessor contextAccessor, ILogger<WardController> logger)
        {
            _wardService = wardService;
            _contextAccessor = contextAccessor;
            _logger = logger;
        }

        /// <summary>
        /// Adds a new Municipal Ward.
        /// </summary>
        /// <param name="model">The ward details provided by the user.</param>
        /// <returns>A view if validation fails; otherwise, redirects to the initial setup page on success.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the <paramref name="model"/> is null.</exception>
        public async Task<IActionResult> AddMunicipalWard(WardViewModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            var validationResponse = await _wardService.AddWardAsync(model);

            if (validationResponse.IsError)
            {
                TempData["error"] = validationResponse.Message;
                ModelState.AddModelError(string.Empty, validationResponse.ErrorDescription ?? "An error occurred while creating the ward.");
                return View(model);
            }

            TempData["success"] = "Municipal Ward added successfully";

            return RedirectToAction("InitialSetup", "Configurations");
        }

        /// <summary>
        /// Retrieves all wards for the specified municipality.
        /// </summary>
        /// <param name="municipalityId">The unique identifier of the municipality.</param>
        /// <returns>A JSON result containing the list of wards for the municipality.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="municipalityId"/> is an empty Guid.</exception>
        public async Task<JsonResult> GetWardByMunicipality(Guid municipalityId)
        {
            Guard.AgainstEmptyGuid(municipalityId, nameof(municipalityId));

            var municipality = await _wardService.GetWardsByMunicipality(municipalityId);

            var results = municipality.Select(m => new
            {
                id = m.Id,
                name = m.Description
            });

            return Json(municipality);
        }
    }

}
