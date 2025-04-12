// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    12/04/2025 04:48 AM
// Purpose:         Defines the VillageController Class

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
#endregion


namespace ForekBase.Web.Controllers.Handlers.VillageHandlers
{
    public class VillageController : Controller
    {
        #region Fields
        public readonly IUnitOfWork _unitOfWork;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<VillageController> _logger;
        private readonly IVillageService _villageService;
        #endregion

        public VillageController(IUnitOfWork unitOfWork, IHttpContextAccessor contextAccessor, ILogger<VillageController> logger, IVillageService villageService)
        {
            _unitOfWork = unitOfWork;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _villageService = villageService;
        }

        [HttpGet]
        public async Task<IActionResult> CreateVillage()
        {
            var chiefs = await _unitOfWork.Chief.GetAllAsync<Chief>();

            var chiefList = chiefs.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),

                Text = $"{c.Name} {c.LastName}"
            });

            ViewBag.ChiefId = new SelectList(chiefList, "Value", "Text");

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVillage(CreateVillageViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var response = await _villageService.CreateVillageAsync(model);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
                ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while creating the village.");
                return View(model);
            }

            TempData["success"] = "Village created successfully!";
            return RedirectToAction(nameof(RetrieveVillages));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateVillage(Guid id, UpdateVillageViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var response = await _villageService.UpdateVillageAsync(id, model);

            if (response.IsError)
            {
                ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "Failed to update village.");
                _logger.LogWarning("Failed to update village with ID {VillageId}: {Error}", id, response.ErrorDescription);
                return View(model);
            }

            TempData["SuccessMessage"] = "Village successfully updated!";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> RetrieveVillages()
        {
            var villages = await _villageService.GetAllVillagesAsync();

            if (villages == null || !villages.Any())
            {
                _logger.LogWarning("No villages found.");
                TempData["error"] = "No villages available.";
                return View(new List<VillageViewModel>());
            }

            var vmList = villages.Select(v => new VillageViewModel
            {
                Name = v.Name,
                ChiefNames = _villageService.GetChiefNameById(v.ChiefId).GetAwaiter().GetResult(),
                ChiefId = v.ChiefId,
                Description = v.Description,
                FoundedDate = v.FoundedDate,
                Code = v.Code,
                Culture = v.Culture,
                Id = v.Id,
                LandHectares = v.LandHectares,
                Language = v.Language,
                Population = v.Population,
                Province = v.Province,
                Region = v.Region,
                Tribe = v.Tribe
            }).ToList();

            return View(vmList);
        }

        [HttpGet]
        public async Task<IActionResult> RetrieveVillage(Guid id)
        {
            var village = await _villageService.GetVillageAsync(id);

            if (village == null)
            {
                _logger.LogWarning("Village with ID {VillageId} not found.", id);
                return NotFound("The requested village could not be found.");
            }

            return View(village);
        }
    }
}
