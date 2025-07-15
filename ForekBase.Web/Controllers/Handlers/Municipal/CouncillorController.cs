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
       
        public async Task<IActionResult> AddCouncillor(CouncillorViewModel model)
        {
            if(model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            var validationResponse = await _councillorService.AddCouncillorAsync(model);

            if (validationResponse.IsError)
            {
                TempData["error"] = validationResponse.Message;
                ModelState.AddModelError(string.Empty, validationResponse.ErrorDescription ?? "An error occurred while saving the councillor.");
                return View(model);
            }

            TempData["success"] = "Councillor added successfully";

            return RedirectToAction("InitialSetup", "Configurations");

        }

       
    }
}
