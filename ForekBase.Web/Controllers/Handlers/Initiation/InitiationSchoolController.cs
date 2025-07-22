// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/06/2025 12:24 PM
// Purpose:         Defines the InitiationSchoolController 

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Utility;
using ForekBase.Application.Service;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Initiation;
using ForekBase.Application.Service.Municipal;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Municipal;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Hosting;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Initiation
{
    /// <summary>
    /// Controller for managing service Initiation-School.
    /// </summary>
    public class InitiationSchoolController : Controller
    {
        #region Fields

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary
        private readonly ILogger<InitiationSchoolController> _logger;

        /// <summary>
        /// Service for performing Initiation-School related business logic.
        /// </summary>
        private readonly IInitiationSchoolService _initiationSchoolService;

        /// <summary>
        /// Service for performing service village-related business logic.
        /// </summary>
        private readonly IVillageService _villageService;

        /// <summary>
        /// Service for performing municipality-related business logic.
        /// </summary>
        private readonly IMunicipalityService _municipalityService;

        /// <summary>
        /// Service for performing circumcision-initiation related business logic.
        /// </summary>
        private readonly ICircumcisionInitiateService _circumcisionInitiateService;

        /// <summary>
        /// Service for performing community-member related business logic.
        /// </summary>
        private readonly ICommunityMembersService _membersService;
        private readonly IWebHostEnvironment _hostEnvironment;

        #endregion

        /// <summary>
        /// Initializes a new instance of the Initiation-School class.
        /// </summary>
        /// <param name="initiationSchoolService">The service for managing Initiation-School data.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <param name="villageService">The village service.</param>
        /// <param name="municipalityService">The municipality service.</param>
        public InitiationSchoolController(IInitiationSchoolService initiationSchoolService, ILogger<InitiationSchoolController> logger, IVillageService villageService, IMunicipalityService municipalityService, IWebHostEnvironment hostEnvironment, ICircumcisionInitiateService circumcisionInitiateService, ICommunityMembersService membersService)
        {
            _initiationSchoolService = initiationSchoolService ?? throw new ArgumentNullException(nameof(initiationSchoolService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _villageService = villageService ?? throw new ArgumentNullException(nameof(villageService));
            _municipalityService = municipalityService ?? throw new ArgumentNullException(nameof(municipalityService)); ;
            _hostEnvironment = hostEnvironment ?? throw new ArgumentException(nameof(hostEnvironment));
            _circumcisionInitiateService = circumcisionInitiateService ?? throw new ArgumentException(nameof(circumcisionInitiateService));
            _membersService = membersService ?? throw new ArgumentException(nameof(membersService));
        }

        /// <summary>
        /// Handles the HTTP GET request to display the form for adding a new Initiation-School.
        /// </summary>
        /// <returns>A view with a form to add a new Initiation-School.</returns>
        public async Task<IActionResult> Index()
        {
            var villages = await _villageService.GetAllVillagesAsync();
            Guard.AgainstNull(villages, nameof(villages));

            var schools = await _initiationSchoolService.GetAllInitiationSchoolsAsync();
            Guard.AgainstNull(schools, nameof(schools));

            var municipalities = await _municipalityService.GetAllMunicipalities();
            Guard.AgainstNull(municipalities, nameof(municipalities));
            
            var members = await _membersService.GetAllCommunityMembersAsync();
            Guard.AgainstNull(members, nameof(members));

            ViewBag.VillageId = CreateSelectList(villages, v => v.Id.ToString(), v => $"({v.Code}) - {v.Name} <<{v.TraditionalCouncil.Name}>>");
            ViewBag.InitiationSchoolId = CreateSelectList(schools, s => s.Id.ToString(), s => s.Name);
            ViewBag.MunicipalityId = CreateSelectList(municipalities, m => m.Id.ToString(), m => $"({m.Code}) - {m.Name} Municipality <<{m.Province.GetDisplayName()}>>");
            ViewBag.CommunityMemberId = CreateSelectList(members, cm => cm.Id.ToString(), cm => $"{cm.Title} {cm.FullName} {cm.LastName}");

            return View();
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new Initiation-School.
        /// </summary>
        /// <param name="model">The view model containing the Initiation-School details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddInitiationSchool(InitiationSchoolViewModel model)
        {
            try
            {
                var permitUploadResponse = await UploadPermitAsync(model);

                if (permitUploadResponse.IsError)
                {
                    var errorMessage = "AddInitiationSchool: permit upload failed. Initiation schools must have a valid permit.";
                    _logger.LogError("{Error} - Model: {@Model}", errorMessage, model);
                    TempData["error"] = errorMessage;
                    throw new Exception(errorMessage);
                }

                var response = await _initiationSchoolService.AddInitiationSchoolAsync(model);

                if (response.IsError)
                {
                    _logger.LogError("Failed to add Initiation-School: {ErrorMessage}", response.Message);
                    TempData["error"] = response.ErrorDescription;
                    return RedirectToAction(nameof(Index));
                }

                TempData["success"] = "Initiation-School Successfully Registered.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a Initiation-School.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new Initiate.
        /// </summary>
        /// <param name="model">The view model containing the Initiate details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCircumcisionInitiate(CircumcisionInitiateViewModel model)
        {
            try
            {
                var medicaExaminationUploadResponse = await UploadMedicalExaminationAsync(model);

                if (medicaExaminationUploadResponse.IsError)
                {
                    var errorMessage = "AddCircumcisionInitiate: medical-examination upload failed. Initiation schools must have a valid permit.";
                    _logger.LogError("{Error} - Model: {@Model}", errorMessage, model);
                    TempData["error"] = errorMessage;
                    throw new Exception(errorMessage);
                }

                var response = await _circumcisionInitiateService.AddCircumcisionInitiateAsync(model);

                if (response.IsError)
                {
                    _logger.LogError("Failed to register Initiate: {ErrorMessage}", response.Message);
                    TempData["error"] = response.ErrorDescription;
                    return RedirectToAction(nameof(Index));
                }

                TempData["success"] = "Initiate registered Successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding an Initiate.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(Index));
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve all initiates.
        /// </summary>
        /// <returns>A view displaying a list of all initiates.</returns>
        [HttpGet]
        public async Task<IActionResult> GetAllInitiates()
        {
            try
            {
                var initiates = await _circumcisionInitiateService.GetAllCircumcisionInitiatesAsync();
                return View(initiates);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all initiates.");
                TempData["error"] = "An unexpected error occurred while retrieving initiates.";
                return View(Enumerable.Empty<CircumcisionInitiateViewModel>());
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to update an existing Initiate.
        /// </summary>
        /// <param name="model">The view model containing the updated Initiate details.</param>
        /// <returns>A redirect to the list view on success, or the edit view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateInitiate(CircumcisionInitiateViewModel model, CircumcisionPartialViewModel partialViewModel)
        {
            try
            {
                var response = await _circumcisionInitiateService.UpdateCircumcisionInitiateAsync(model,partialViewModel);
                if (response.IsError)
                {
                    _logger.LogError("Failed to update Initiate: {ErrorMessage}", response.Message);
                    TempData["error"] = "Error: Update failed.";
                    return View(model);
                }

                TempData["success"] = "Initiate details Updated Successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while updating a Initiate.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return View(nameof(Index));
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve all initiation schools.
        /// </summary>
        /// <returns>A view displaying a list of all initiation schools.</returns>
        [HttpGet]
        public async Task<IActionResult> GetInitiationSchools(InitiationSchoolViewModel model)
        {
            try
            {
                var schools = await _initiationSchoolService.GetAllInitiationSchoolsAsync();
                return View(schools);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve initiation schools.");
                TempData["error"] = "An unexpected error occurred while retrieving initiation schools.";
                return View(Enumerable.Empty<InitiationSchoolViewModel>());
            }
        }

        /// <summary>
        /// Downloads a file from the specified folder.
        /// </summary>
        /// <param name="filename">The name of the file to download.</param>
        /// <param name="folder">The folder where the file is located.</param>
        /// <returns>A file result for downloading the file.</returns>
        public IActionResult FileDownload(string filename, string folder)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filename))
                {
                    TempData["error"] = "File name cannot be null or empty.";
                    return Content("Sorry, no attachment found!!!");
                }

                const string root = "wwwroot";

                var directoryRoot = Directory.GetCurrentDirectory() + "\\" + root;

                string filePath = directoryRoot + filename;

                if (!System.IO.File.Exists(filePath))
                {
                    TempData["error"] = "The specified file does not exist.";

                    return Content("Sorry, the file does not exist!!!");
                }

                var contentType = GetContentType(filePath);

                var fileBytes = System.IO.File.ReadAllBytes(filePath);

                return File(fileBytes, contentType, Path.GetFileName(filePath));
            }
            catch (Exception ex)
            {
                TempData["error"] = $"An error occurred: {ex.Message}";

                return RedirectToAction("Index","Home");
            }
        }

        #region Private
        /// <summary>
        /// Creates a <see cref="SelectList"/> from a generic collection using specified value and text selectors.
        /// </summary>
        /// <typeparam name="T">The type of items in the collection.</typeparam>
        /// <param name="items">The collection of items to convert into a select list.</param>
        /// <param name="valueSelector">A function that selects the value for each item.</param>
        /// <param name="textSelector">A function that selects the display text for each item.</param>
        /// <returns>
        /// A <see cref="SelectList"/> populated with <see cref="SelectListItem"/> objects,
        /// using the provided selectors for the value and display text.
        /// </returns>
        private static SelectList CreateSelectList<T>(IEnumerable<T> items,Func<T, string> valueSelector,Func<T, string> textSelector)
        {
            var selectListItems = items.Select(item => new SelectListItem
            {
                Value = valueSelector(item),
                Text = textSelector(item)
            });

            return new SelectList(selectListItems, "Value", "Text");
        }

        /// <summary>
        /// Uploads an a permit by saving the provided file to the server.
        /// </summary>
        /// <param name="initiationSchoolViewModel">The attachment to be uploaded, containing the file and associated metadata.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task<ValidationResponse> UploadPermitAsync(InitiationSchoolViewModel initiationSchoolViewModel)
        {
            if (initiationSchoolViewModel.PermitFile == null || initiationSchoolViewModel.PermitFile.Length == 0)
            {
                return new ValidationResponse("File is missing or empty.");
            }

            try
            {
                string wwwRootPath = _hostEnvironment.WebRootPath;

                string fileName = Path.GetFileNameWithoutExtension(initiationSchoolViewModel.PermitFile.FileName);

                string extension = Path.GetExtension(initiationSchoolViewModel.PermitFile.FileName);
                string originalFileName = Path.GetFileNameWithoutExtension(initiationSchoolViewModel.PermitFile.FileName);

                string sanitizedFileName = Path.GetInvalidFileNameChars().Aggregate(originalFileName,
                (current, c) => current.Replace(c.ToString(), ""));

                initiationSchoolViewModel.FilePath = sanitizedFileName = sanitizedFileName + Guid.NewGuid() + extension;

                string path = Path.Combine(wwwRootPath + "/Logos/", sanitizedFileName);

                using (var fileStream = new FileStream(path, FileMode.Create))
                {
                    await initiationSchoolViewModel.PermitFile.CopyToAsync(fileStream);

                    return new ValidationResponse();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to upload permit.....");
                return new ValidationResponse("An error occurred while uploading the permit....");
            }
        }
        private async Task<ValidationResponse> UploadMedicalExaminationAsync(CircumcisionInitiateViewModel circumcisionInitiateViewModel)
        {
            if (circumcisionInitiateViewModel.MedicalExaminationFile == null || circumcisionInitiateViewModel.MedicalExaminationFile.Length == 0)
            {
                return new ValidationResponse("File is missing or empty.");
            }

            try
            {
                string wwwRootPath = _hostEnvironment.WebRootPath;

                string fileName = Path.GetFileNameWithoutExtension(circumcisionInitiateViewModel.MedicalExaminationFile.FileName);

                string extension = Path.GetExtension(circumcisionInitiateViewModel.MedicalExaminationFile.FileName);
                string originalFileName = Path.GetFileNameWithoutExtension(circumcisionInitiateViewModel.MedicalExaminationFile.FileName);

                string sanitizedFileName = Path.GetInvalidFileNameChars().Aggregate(originalFileName,
                (current, c) => current.Replace(c.ToString(), ""));

                circumcisionInitiateViewModel.MedicalExaminationFilePath = sanitizedFileName = sanitizedFileName + Guid.NewGuid() + extension;

                string path = Path.Combine(wwwRootPath + "/Logos/", sanitizedFileName);

                using (var fileStream = new FileStream(path, FileMode.Create))
                {
                    await circumcisionInitiateViewModel.MedicalExaminationFile.CopyToAsync(fileStream);

                    return new ValidationResponse();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to upload examination.....");
                return new ValidationResponse("An error occurred while uploading the examination....");
            }
        }
        /// <summary>
        /// Determines the content type based on the file extension.
        /// </summary>
        /// <param name="filePath">The file path to analyze.</param>
        /// <returns>The MIME type as a string, or null if unknown.</returns>
        private string GetContentType(string filePath)
        {
            var provider = new FileExtensionContentTypeProvider();

            return provider.TryGetContentType(filePath, out var contentType)
                ? contentType
                : null;
        }
        #endregion
    }
}
