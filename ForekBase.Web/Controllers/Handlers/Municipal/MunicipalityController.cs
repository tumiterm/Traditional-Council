// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 17:58 PM
// Purpose:         Defines the MunicipalityController Class

#region Usings
using AutoMapper;

using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Municipal;
using ForekBase.Web.UIHelper;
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
        /// <remarks>
        /// A failed logo upload used to <c>throw</c>, taking the whole registration down with
        /// a 500 - the third place in this application to do that. A logo is presentation,
        /// not identity: the municipality is registered without one and the clerk is told.
        /// The service error path returned <c>View(model)</c>, and there is no Municipality
        /// view, so that was a 500 in place of the message it was trying to show.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddMunicipality(MunicipalityViewModel model, CancellationToken cancellationToken)
        {
            if (model == null)
            {
                _logger.LogError("AddMunicipality: Received a null MunicipalityViewModel.");
                TempData["error"] = "Invalid municipality data.";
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

            var logoUploadResponse = await UploadLogoAsync(model);

            if (logoUploadResponse.IsError)
            {
                _logger.LogWarning("Logo upload failed for {Municipality}: {Reason}", model.Name, logoUploadResponse.Message);
            }

            var validationResponse = await _municipalityService.AddMunicipalityAsync(model, cancellationToken);

            if (validationResponse.IsError)
            {
                TempData["error"] = validationResponse.Message;
                return RedirectToSetup();
            }

            // One message or the other: the notification partial fires an alert per key and
            // the second would simply replace the first on screen.
            if (logoUploadResponse.IsError)
            {
                TempData["warning"] = $"The municipality was added, but its logo was not saved: {logoUploadResponse.Message}";
            }
            else
            {
                TempData["success"] = "Municipality successfully added.";
            }

            _logger.LogInformation("AddMunicipality: Municipality '{MunicipalityName}' added successfully.", model.Name);

            return RedirectToSetup();
        }

        /// <summary>Sends the clerk back to the setup screen that holds the form.</summary>
        private IActionResult RedirectToSetup()
            => RedirectToAction("InitialSetup", "Configurations");

        [HttpGet]
        public async Task<IActionResult> GetMunicipalityByVillage(Guid villageId, CancellationToken cancellationToken)
        {
            var municipality = await _municipalityService.GetMunicipalityByVillage(villageId, cancellationToken);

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
        /// <remarks>
        /// Delegates to <see cref="ImageUpload"/>, the same helper the village controller
        /// uses: it treats a missing file as the normal case and checks the size, the
        /// extension and the file's actual leading bytes. The hand-rolled version this
        /// replaces accepted any extension, kept part of the caller's own file name in a
        /// path served to browsers, checked no size, and assumed the Logos folder existed.
        /// </remarks>
        private async Task<ValidationResponse> UploadLogoAsync(MunicipalityViewModel municipalityViewModel)
        {
            try
            {
                var (fileName, response) = await ImageUpload.SaveAsync(
                    municipalityViewModel.LogoFile, "Logos", _hostEnvironment.WebRootPath);

                if (response.IsError)
                {
                    return response;
                }

                if (fileName != null)
                {
                    municipalityViewModel.Logo = fileName;
                }

                return new ValidationResponse();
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
