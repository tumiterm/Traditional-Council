// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 15:35 PM
// Purpose:         Defines the CouncillorController Class

#region Usings
using ForekBase.Application.Service.Municipal;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Municipal
{
    public class CouncillorController : Controller
    {
        #region Private Fields
        private readonly ICouncillorService _councillorService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<CouncillorController> _logger;
        #endregion
        public CouncillorController(ICouncillorService councillorService, IHttpContextAccessor contextAccessor, ILogger<CouncillorController> logger)
        {
            _councillorService = councillorService;
            _contextAccessor = contextAccessor;
            _logger = logger;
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
        public async Task<IActionResult> AddCouncillor(CouncillorViewModel model)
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

            var validationResponse = await _councillorService.AddCouncillorAsync(model);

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
