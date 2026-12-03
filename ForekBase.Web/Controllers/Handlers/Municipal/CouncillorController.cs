// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 15:35 PM
// Purpose:         Defines the CouncillorController Class

#region Usings
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Common.Utility;
using ForekBase.Application.Service.TradCouncil;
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
        private readonly ICouncilMunicipalWardService _councilWardService;
        private readonly IWardService _wardService;
        private readonly ITraditionalCouncilService _councilService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<CouncillorController> _logger;
        #endregion

        public CouncillorController(
            ICouncillorService councillorService,
            IMunicipalityService municipalityService,
            ICouncilMunicipalWardService councilWardService,
            IWardService wardService,
            ITraditionalCouncilService councilService,
            IHttpContextAccessor contextAccessor,
            ILogger<CouncillorController> logger)
        {
            _councillorService = councillorService;
            _municipalityService = municipalityService;
            _councilWardService = councilWardService;
            _wardService = wardService;
            _councilService = councilService;
            _contextAccessor = contextAccessor;
            _logger = logger;
        }

        /// <summary>
        /// Records a change in a councillor's standing.
        /// </summary>
        /// <param name="id">The councillor's unique identifier.</param>
        /// <param name="status">The standing to move them to.</param>
        /// <param name="reason">Why. Required for anything that takes them out of office.</param>
        /// <param name="effectiveOn">When it took effect.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the councillor list.</returns>
        /// <remarks>
        /// Separate from the edit form on purpose: a resignation, suspension or death is a
        /// recorded event with a reason and a date, not a dropdown on a details screen.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetCouncillorStatus(Guid id, eAppointmentStatus status, string reason, DateTime? effectiveOn, CancellationToken cancellationToken)
        {
            var response = await _councillorService.SetStatusAsync(id, status, reason, effectiveOn, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError ? response.Message : $"Councillor recorded as {status.GetDisplayName().ToLowerInvariant()}.";

            return RedirectToAction(nameof(CouncillorList));
        }

        /// <summary>
        /// Returns a councillor's history: changes of standing and party, and wards held.
        /// </summary>
        /// <param name="id">The councillor's unique identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>The history as JSON, for the screen to render.</returns>
        [HttpGet]
        public async Task<JsonResult> CouncillorHistory(Guid id, CancellationToken cancellationToken)
        {
            var history = await _councillorService.GetHistoryAsync(id, cancellationToken);

            return Json(history.Select(h => new
            {
                on = h.On.ToString("yyyy-MM-dd"),
                what = h.What,
                detail = h.Detail,
                reason = h.Reason,
                recordedBy = h.RecordedBy,
            }));
        }

        /// <summary>
        /// Declares that this council's communities fall within a municipal ward.
        /// </summary>
        /// <param name="traditionalCouncilId">The council.</param>
        /// <param name="wardId">The municipal electoral ward.</param>
        /// <param name="notes">An optional note.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the councillor list.</returns>
        /// <remarks>
        /// Councillors are shared across councils, so this is what decides which of them this
        /// council sees. Without at least one declared ward the list is empty - deliberately,
        /// since the alternative is showing every councillor in the country.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeclareMunicipalWard(Guid traditionalCouncilId, Guid wardId, string notes, CancellationToken cancellationToken)
        {
            var response = await _councilWardService.DeclareAsync(traditionalCouncilId, wardId, notes, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError ? response.Message : "Municipal ward declared.";

            return RedirectToAction(nameof(CouncillorList));
        }

        /// <summary>
        /// Withdraws a declared municipal ward.
        /// </summary>
        /// <param name="id">The declaration's identifier.</param>
        /// <param name="cancellationToken">A token to observe while waiting.</param>
        /// <returns>A redirect back to the councillor list.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WithdrawMunicipalWard(Guid id, CancellationToken cancellationToken)
        {
            var response = await _councilWardService.WithdrawAsync(id, cancellationToken);

            TempData[response.IsError ? "error" : "success"] =
                response.IsError ? response.Message : "Municipal ward withdrawn.";

            return RedirectToAction(nameof(CouncillorList));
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

            // The declared wards are on this screen because that is where their absence is
            // felt: with none declared, the list above is empty and the reason is not
            // otherwise visible anywhere.
            ViewBag.DeclaredWards = await _councilWardService.GetDeclaredWardsAsync(cancellationToken);
            ViewBag.AllWards = await _wardService.GetWardsForSelectAsync(cancellationToken);
            ViewBag.Councils = await _councilService.GetTraditionalCouncilsForSelectAsync(cancellationToken);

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
