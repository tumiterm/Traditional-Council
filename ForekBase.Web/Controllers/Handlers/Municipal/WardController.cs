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
        /// <remarks>
        /// <para>
        /// This had no <c>[HttpPost]</c> and no antiforgery token, and the form that posts to
        /// it carried no <c>method</c> either - so <b>adding a ward was a GET</b>. The ward's
        /// details travelled in the query string, into browser history and the server log,
        /// and any page on the internet could create a ward in this installation by pointing
        /// an image at the URL.
        /// </para>
        /// <para>
        /// It also threw <c>ArgumentNullException</c> on a null model, and returned
        /// <c>View(model)</c> on a service error - there is no Ward view, so that was a 500
        /// in place of the message it was trying to show.
        /// </para>
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMunicipalWard(WardViewModel model, CancellationToken cancellationToken)
        {
            if (model == null)
            {
                TempData["error"] = "Invalid ward data.";
                return RedirectToSetup();
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m)));

                return RedirectToSetup();
            }

            var validationResponse = await _wardService.AddWardAsync(model, cancellationToken);

            if (validationResponse.IsError)
            {
                TempData["error"] = validationResponse.Message;
                return RedirectToSetup();
            }

            TempData["success"] = "Municipal Ward added successfully";

            return RedirectToSetup();
        }

        /// <summary>
        /// Takes a ward out of use, keeping the record.
        /// </summary>
        /// <param name="id">The ward's unique identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the setup screen.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateWard(Guid id, CancellationToken cancellationToken)
        {
            var response = await _wardService.DeactivateWardAsync(id, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError ? response.Message : "Ward deactivated.";

            return RedirectToSetup();
        }

        /// <summary>Sends the clerk back to the setup screen that holds the ward form.</summary>
        private IActionResult RedirectToSetup()
            => RedirectToAction("InitialSetup", "Configurations");

        /// <summary>
        /// Retrieves all wards for the specified municipality.
        /// </summary>
        /// <param name="municipalityId">The unique identifier of the municipality.</param>
        /// <returns>A JSON result containing the list of wards for the municipality.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="municipalityId"/> is an empty Guid.</exception>
        /// <remarks>
        /// <para>
        /// The shape is pinned deliberately. This endpoint feeds ward dropdowns on the plot,
        /// cultural-event and setup screens, and all three read <c>id</c> and
        /// <c>description</c> - so those two names are the contract.
        /// </para>
        /// <para>
        /// It used to project <c>{ id, name }</c> into a local that was then **thrown away**,
        /// returning the whole view model instead; the dropdowns only worked because that
        /// model happens to carry a <c>Description</c>. Returning the view model also meant
        /// serialising its <c>Municipality</c> entity to the browser. And the guard on an
        /// empty id throws, so clearing the municipality select produced a 500 rather than an
        /// empty list.
        /// </para>
        /// </remarks>
        [HttpGet]
        public async Task<JsonResult> GetWardByMunicipality(Guid municipalityId, CancellationToken cancellationToken)
        {
            var wards = await _wardService.GetWardsByMunicipality(municipalityId, cancellationToken);

            return Json(wards.Select(w => new
            {
                id = w.Id,
                number = w.Number,
                description = w.Description,
            }));
        }
    }

}
