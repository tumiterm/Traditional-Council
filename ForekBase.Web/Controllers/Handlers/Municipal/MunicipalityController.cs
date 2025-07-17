// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 17:58 PM
// Purpose:         Defines the MunicipalityController Class

#region Usings
using AutoMapper;
using Azure;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Municipal;
using ForekBase.Domain.Entities.ViewModels.Village;
using ForekBase.Web.Controllers.Handlers.Community;
using ForekBase.Web.Controllers.Handlers.Council;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Municipal
{
    /// <summary>
    /// Controller for managing municipal operations.
    /// </summary>
    public class MunicipalityController : Controller
    {
        #region Private Fields
        private readonly IMunicipalityService _municipalityService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<MunicipalityController> _logger;
        private readonly IWebHostEnvironment _hostEnvironment;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="MunicipalityController"/> class.
        /// </summary>
        /// <param name="contextAccessor">Provides access to the current HTTP context.</param>
        /// <param name="logger">Logger instance for logging trad council controller events.</param>
        /// <param name="municipalityService">Service for retrieving and managing trad council-related data.</param>
        public MunicipalityController(IMunicipalityService municipalityService, IHttpContextAccessor contextAccessor, ILogger<MunicipalityController> logger, IWebHostEnvironment hostEnvironment)
        {
            _municipalityService = municipalityService;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _hostEnvironment = hostEnvironment;
        }

        /// <summary>
        /// Handles the addition of a new municipality, including logo upload and model validation.
        /// </summary>
        /// <param name="model">The view model containing municipality details and the logo file.</param>
        /// <returns>An IActionResult representing the result of the add operation.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMunicipality(MunicipalityViewModel model)
        {
            if(model == null)
            {
                _logger.LogError("AddMunicipality: Received a null MunicipalityViewModel.");
                return BadRequest(new { Error = "Invalid municipality data." });
            }

            var logoUploadResponse = await UploadLogoAsync(model);

            if (logoUploadResponse.IsError)
            {
                var errorMessage = "AddMunicipality: Logo upload failed. Municipalities must have a logo.";
                _logger.LogError("{Error} - Model: {@Model}", errorMessage, model);
                TempData["error"] = errorMessage;
                throw new Exception(errorMessage);
            }

            var validationResponse = await _municipalityService.AddMunicipalityAsync(model);

            if (validationResponse.IsError)
            {
                TempData["error"] = validationResponse.Message;
                ModelState.AddModelError(string.Empty, validationResponse.ErrorDescription ?? "An error occurred while registering the municipality."); return View(model);
            }

            TempData["success"] = "Municipality successfully added.";
            _logger.LogInformation("AddMunicipality: Municipality '{MunicipalityName}' added successfully.", model.Name);

            return RedirectToAction("InitialSetup", "Configurations");
        }

        [HttpGet]
        public async Task<IActionResult> GetMunicipalityByVillage(Guid villageId)
        {
            var municipality = await _municipalityService.GetMunicipalityByVillage(villageId);

            if (municipality == null)
                return Json(null);

            return Json(new
            {
                id = municipality.Id,
                name = municipality.Name
            });
        }

        #region Private
        /// <summary>
        /// Uploads an a logo for the Municipality by saving the provided file to the server.
        /// </summary>
        /// <param name="municipalityViewModel">The attachment to be uploaded, containing the file and associated metadata.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task<ValidationResponse> UploadLogoAsync(MunicipalityViewModel municipalityViewModel)
        {
            if (municipalityViewModel.LogoFile == null || municipalityViewModel.LogoFile.Length == 0)
            {
                return new ValidationResponse("Logo file is missing or empty.");
            }

            try
            {
                string wwwRootPath = _hostEnvironment.WebRootPath;

                string fileName = Path.GetFileNameWithoutExtension(municipalityViewModel.LogoFile.FileName);

                string extension = Path.GetExtension(municipalityViewModel.LogoFile.FileName);
                string originalFileName = Path.GetFileNameWithoutExtension(municipalityViewModel.LogoFile.FileName);

                string sanitizedFileName = Path.GetInvalidFileNameChars().Aggregate(originalFileName,
                (current, c) => current.Replace(c.ToString(), ""));

                municipalityViewModel.Logo = sanitizedFileName = sanitizedFileName + Guid.NewGuid() + extension;

                string path = Path.Combine(wwwRootPath + "/Logos/", sanitizedFileName);

                using (var fileStream = new FileStream(path, FileMode.Create))
                {
                    await municipalityViewModel.LogoFile.CopyToAsync(fileStream);

                    return new ValidationResponse();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to upload logo for municipality.");
                return new ValidationResponse("An error occurred while uploading the logo.");
            }
        }
        #endregion
    }
}
