// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    18/04/2025 10:25 PM
// Purpose:         Defines the FamilyController

#region Usings
using Azure;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels.Family;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.FamilyHandler

{
    public class FamilyController : Controller
    {
        #region Private Fields
        public readonly IFamilyService _familyService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<FamilyController> _logger;
        #endregion
        public FamilyController(IFamilyService familyService, IHttpContextAccessor contextAccessor, ILogger<FamilyController> logger)
        {
            _familyService = familyService;
            _contextAccessor = contextAccessor;
            _logger = logger;
        }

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

                if(response.IsSuccess)
                {
                    TempData["error"] = response.Message;
                    ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while creating the family.");
                    return View(model);
                }

            TempData["success"] = "Family registered successfully!";

            return RedirectToAction(nameof(GetVillageFamilies), new { villageId = model.VillageId});

        }

        [HttpGet]
        public async Task<IActionResult> GetVillageFamilies(Guid villageId)
        {
            if (villageId == Guid.Empty)
            {
                ModelState.AddModelError("", "Invalid village selected.");
                return View("Error");
            }

            var familyList = await _familyService.GetFamiliesByVillageIdAsync(villageId);

            if (familyList == null || !familyList.Any())
            {
                ViewBag.Message = "No families found for the selected village.";

                return View("NoFamilies");
            }

            return View(familyList);
        }
    }
}
