// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 12:46 PM
// Purpose:         Defines the WardController Class

#region Usings
using ForekBase.Application.Service.Municipal;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Municipal
{
    public class WardController : Controller
    {
        #region Private Fields
        private readonly IWardService _wardService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<WardController> _logger;
        #endregion
        public WardController(IWardService wardService, IHttpContextAccessor contextAccessor, ILogger<WardController> logger)
        {
            _wardService = wardService;
            _contextAccessor = contextAccessor;
            _logger = logger;
        }
      
        public async Task<IActionResult> AddMunicipalWard(WardViewModel model)
        {
            if(model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            var validationResponse = await _wardService.AddWardAsync(model);

            if(validationResponse.IsError)
            {
                TempData["error"] = validationResponse.Message;
                ModelState.AddModelError(string.Empty, validationResponse.ErrorDescription ?? "An error occurred while creating the ward.");
                return View(model);
            }

            TempData["success"] = "Municipal Ward added successfully";

            return RedirectToAction("InitialSetup", "Configurations");
        }
        public async Task<JsonResult> GetWardByMunicipality(Guid municipalityId)
        {
            if(municipalityId == Guid.Empty)
            {
                throw new ArgumentException(nameof(municipalityId));
            }

            var municipality = await _wardService.GetWardsByMunicipality(municipalityId);

            return Json(municipality);
        }
    }
}
