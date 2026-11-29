// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    12/04/2025 04:48 AM
// Purpose:         Defines the VillageController 

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Web.UIHelper;
using ForekBase.Domain.Entities.Common;
using ForekBase.Application.Service;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Globalization;
#endregion

namespace ForekBase.Web.Controllers.Handlers.VillageHandlers
{
    /// <summary>
    /// Controller responsible for managing village-related operations such as creating,
    /// updating, retrieving, and viewing village information.
    /// </summary>
    public class VillageController : Controller
    {
        #region Fields

        /// <summary>
        /// Provides access to the unit of work for data operations.
        /// </summary>
        public readonly IUnitOfWork _unitOfWork;

        /// <summary>
        /// Provides access to the current HTTP context.
        /// </summary>
        private readonly IHttpContextAccessor _contextAccessor;

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary
        private readonly ILogger<VillageController> _logger;

        /// <summary>
        /// Service for performing village-related business logic.
        /// </summary>
        private readonly IVillageService _villageService;
        private readonly IWebHostEnvironment _hostEnvironment;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="VillageController"/> class.
        /// </summary>
        /// <param name="unitOfWork">The unit of work instance.</param>
        /// <param name="contextAccessor">Provides access to the HTTP context.</param>
        /// <param name="logger">Logger instance for logging information.</param>
        /// <param name="villageService">Village service instance for business logic.</param>
        /// <param name="hostEnvironment">The web host environment for accessing server paths and files.</param>
        public VillageController(IUnitOfWork unitOfWork, IHttpContextAccessor contextAccessor, ILogger<VillageController> logger, IVillageService villageService, IWebHostEnvironment hostEnvironment)
        {
            _unitOfWork = unitOfWork;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _villageService = villageService;
            _hostEnvironment = hostEnvironment;
        }

        /// <summary>
        /// Displays the view for creating a new village.
        /// </summary>
        /// <returns>The create village view with chief dropdown list.</returns>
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

        /// <summary>
        /// Handles the submission of the village creation form.
        /// </summary>
        /// <param name="model">The data for the new village.</param>
        /// <returns>Redirects to village list on success, otherwise redisplays form with error.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVillage(CreateVillageViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // The logo is optional. LogoUploader used to dereference model.LogoFile.FileName
            // with no null check, so creating a village without one threw a
            // NullReferenceException and the request 500'd -- every village created without
            // a logo failed.
            var logo = await LogoUploader(model);

            if (logo.IsError)
            {
                TempData["error"] = logo.ErrorDescription;
                ModelState.AddModelError(nameof(model.LogoFile), logo.ErrorDescription);
                return View(model);
            }

            var response = await _villageService.CreateVillageAsync(model);

            if (response.IsError)
            {
                TempData["error"] = response.ErrorDescription ?? response.Message;
                ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while creating the village.");
                return View(model);
            }

            TempData["success"] = "Village created successfully!";
            return RedirectToAction(nameof(RetrieveVillages));
        }

        /// <summary>
        /// Updates the village with the specified ID using the given data.
        /// </summary>
        /// <param name="id">The unique identifier of the village.</param>
        /// <param name="model">The updated village data.</param>
        /// <returns>Redirects to the index view on success, or redisplays the form with errors.</returns>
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

        /// <summary>
        /// Retrieves a list of all villages and displays them.
        /// </summary>
        /// <returns>The view displaying all villages.</returns>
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
                // Was GetChiefNameByIdAsync(...).GetAwaiter().GetResult() inside this
                // projection: a blocking wait on an async call, once per village, which is a
                // thread-starvation and deadlock risk as well as a query per row. The council
                // is already eagerly loaded by GetAllVillagesAsync, so the chief name is
                // resolved from it below without another round trip.
                ChiefNames = v.ChiefNames,
                AssociativeChiefId = v.AssociativeChiefId,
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
                Tribe = v.Tribe,
                LogoUrl = v.LogoUrl,
                TraditionalCouncil = v.TraditionalCouncil,
                TraditionalCouncilId = v.TraditionalCouncilId,

            }).ToList();

            return View(vmList);
        }

        /// <summary>
        /// Displays detailed information about a specific village.
        /// </summary>
        /// <param name="id">The unique identifier of the village.</param>
        /// <returns>The view displaying village details, or 404 if not found.</returns>
        [HttpGet]
        public async Task<IActionResult> VillageInformation(Guid id)
        {
            var village = await _villageService.GetVillageAsync(id);

            // The null check used to sit below the coordinate parsing, which dereferenced
            // village first - so a village that was not found threw a NullReferenceException
            // instead of returning the 404 the check was written to return.
            if (village == null)
            {
                _logger.LogWarning("Village with ID {VillageId} not found.", id);
                return NotFound("The requested village could not be found.");
            }

            var rawLat = village.Latitude.ToString();
            var rawLong = village.Longitude.ToString();

            var latitude = double.Parse(rawLat.Replace(',', '.'), CultureInfo.InvariantCulture);
            var longitude = double.Parse(rawLong.Replace(',', '.'), CultureInfo.InvariantCulture);

            ViewBag.ChiefNames = await _villageService.GetChiefNameByIdAsync(village.TraditionalCouncil.ChiefId);

            VillageViewModel model = new VillageViewModel
            {
                Latitude = latitude,
                Longitude = longitude,
                ChiefNames = await _villageService.GetChiefNameByIdAsync(village.TraditionalCouncil.ChiefId),
                Description = village.Description,
                FoundedDate = village.FoundedDate,
                AssociativeChiefId = village.AssociativeChiefId,
                Code = village.Code,
                Culture = village.Culture,
                //GoogleMapsUrl = village.GoogleMapsUrl,
                Id = village.Id,
                LandHectares = village.LandHectares,
                Language = village.Language,
                LogoUrl = village.LogoUrl,
                Moto = village.Moto,
                Name = village.Name,
                PlaceName = GetPlaceName(village.Latitude, village.Longitude),
                Population = village.Population,
                Province = village.Province,
                Tribe = village.Tribe,
                Region = village.Region,
                TraditionalCouncil = village.TraditionalCouncil,
                TraditionalCouncilId = village.TraditionalCouncilId,
                FileUrl = village.FileUrl
            };

            ViewBag.TraditionalCouncilId = await GetCouncilSelectListAsync();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> GetVillagesByHeadsman(Guid headsmanId)
        {
            var villages = await _villageService.GetVillagesByHeadsman(headsmanId);

            var results = villages.Select(v => new
            {
                id = v.Id,
                name = v.Name,
            });

            return Json(results);
        }

        public IActionResult VillageStats()
        {
            return View(); 
        }

        #region Private
        private async Task<SelectList> GetCouncilSelectListAsync()
        {
            var chiefs = await _unitOfWork.TraditionalCouncil.GetAllAsync<Domain.Entities.TraditionalCouncil>(includes: "Villages,Chief");
            var chiefList = chiefs.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = $"{c.Name} | {c.Region} "
            });
            return new SelectList(chiefList, "Value", "Text");
        }

        private string GetPlaceName(double lat, double lng)
        {
            try
            {
                using (var client = new HttpClient())
                {
                    client.DefaultRequestHeaders.Add("User-Agent", "MyApp/1.0");
                    string url = $"https://nominatim.openstreetmap.org/reverse?format=json&lat={lat}&lon={lng}";
                    var response = client.GetAsync(url).Result;
                    if (response.IsSuccessStatusCode)
                    {
                        var json = response.Content.ReadAsStringAsync().Result;
                        dynamic data = Newtonsoft.Json.JsonConvert.DeserializeObject(json);
                        return data.display_name ?? "Unknown Location";
                    }
                }
            }
            catch (Exception)
            {
                // Log the error if needed
            }

            return "Unknown Location";
        }

        /// <summary>
        /// Uploads a logo for the village by saving the provided file to the server.
        /// </summary>
        /// <param name="village">The attachment to be uploaded, containing the file and associated metadata.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        /// <remarks>
        /// Delegates to <see cref="ImageUpload"/>, which treats a missing file as the normal
        /// case and checks the size, the extension and the file's actual leading bytes. The
        /// previous implementation assumed a file was always present, kept the caller's own
        /// file name in a served path, accepted any extension, assumed the folder existed,
        /// and rethrew with a bare catch that added nothing.
        /// </remarks>
        private async Task<ValidationResponse> LogoUploader(CreateVillageViewModel village)
        {
            try
            {
                var (fileName, response) = await ImageUpload.SaveAsync(
                    village.LogoFile, "Logos", _hostEnvironment.WebRootPath);

                if (response.IsError)
                {
                    return response;
                }

                if (fileName != null)
                {
                    village.LogoUrl = fileName;
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save the village logo.");
                return new ValidationResponse("The logo could not be saved. The village was not created.");
            }
        }
        #endregion
    }
}
