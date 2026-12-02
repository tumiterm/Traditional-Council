// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 15:35 PM
// Purpose:         Defines the CouncillorController Class

#region Usings
using ForekBase.Application.Service.Municipal;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Municipal
{
    public class CouncillorController : Controller
    {
        #region Private Fields
        private readonly ICouncillorService _councillorService;
        private readonly IMunicipalityService _municipalityService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<CouncillorController> _logger;
        #endregion

        public CouncillorController(ICouncillorService councillorService, IMunicipalityService municipalityService, IHttpContextAccessor contextAccessor, ILogger<CouncillorController> logger)
        {
            _councillorService = councillorService;
            _municipalityService = municipalityService;
            _contextAccessor = contextAccessor;
            _logger = logger;
        }

        /// <summary>
        /// Lists councillors, with search and filters.
        /// </summary>
        /// <param name="search">Free text matched against name, surname, ID number and party.</param>
        /// <param name="municipalityId">Limit to one municipality.</param>
        /// <param name="councillorType">Limit to Ward or PR councillors.</param>
        /// <param name="appointmentStatus">Limit to one appointment status.</param>
        /// <param name="includeFormer">Include councillors no longer active.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The councillor list view.</returns>
        /// <remarks>
        /// New, along with the view. There was no councillor screen of any kind: once a
        /// councillor was registered through the setup modal there was no way to see them,
        /// because the service method behind any such screen threw
        /// <c>NotImplementedException</c>.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> CouncillorList(
            string search,
            Guid? municipalityId,
            eCouncillorType? councillorType,
            eAppointmentStatus? appointmentStatus,
            bool includeFormer = false,
            CancellationToken cancellationToken = default)
        {
            var councillors = await _councillorService.GetAllCouncillorsAsync(
                search, municipalityId, councillorType, appointmentStatus, includeFormer, cancellationToken);

            ViewBag.Search = search;
            ViewBag.MunicipalityFilter = municipalityId;
            ViewBag.TypeFilter = councillorType;
            ViewBag.StatusFilter = appointmentStatus;
            ViewBag.IncludeFormer = includeFormer;
            ViewBag.Municipalities = await _municipalityService.GetMunicipalitiesForSelectAsync(cancellationToken);

            return View(councillors.ToList());
        }

        /// <summary>
        /// Updates a councillor's personal, contact and office details.
        /// </summary>
        /// <param name="model">The updated details.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the councillor list.</returns>
        /// <remarks>
        /// Also new: a councillor could not be corrected after registration. The appointment
        /// status is deliberately not editable here - resigning, suspending or retiring a
        /// councillor is a recorded event with a reason and a date, which is Phase C.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateCouncillor(CouncillorViewModel model, CancellationToken cancellationToken)
        {
            if (model == null || model.Id == Guid.Empty)
            {
                TempData["error"] = "No councillor was identified.";
                return RedirectToAction(nameof(CouncillorList));
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m)));

                return RedirectToAction(nameof(CouncillorList));
            }

            var response = await _councillorService.UpdateCouncillorAsync(model, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError ? response.Message : "Councillor details updated.";

            return RedirectToAction(nameof(CouncillorList));
        }
       
        /// <summary>
        /// Adds a municipal councillor.
        /// </summary>
        /// <param name="model">The councillor's details.</param>
        /// <returns>A redirect back to the setup screen.</returns>
        /// <remarks>
        /// This carried no verb attribute and no antiforgery token, and the form that posts
        /// to it had no <c>method</c> - so <b>a councillor was created by GET</b>, the same
        /// hole the ward form had. It also threw on a null model, and returned
        /// <c>View(model)</c> on a service error, for which there is no Councillor view.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCouncillor(CouncillorViewModel model, CancellationToken cancellationToken)
        {
            if (model == null)
            {
                TempData["error"] = "Invalid councillor data.";
                return RedirectToAction("InitialSetup", "Configurations");
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m)));

                return RedirectToAction("InitialSetup", "Configurations");
            }

            var validationResponse = await _councillorService.AddCouncillorAsync(model, cancellationToken);

            if (validationResponse.IsError)
            {
                TempData["error"] = validationResponse.Message;
                return RedirectToAction("InitialSetup", "Configurations");
            }

            TempData["success"] = "Councillor added successfully";

            return RedirectToAction("InitialSetup", "Configurations");
        }

       
    }
}
