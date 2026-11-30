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
        /// <remarks>Was a public field, so any caller could reach the data layer through the controller.</remarks>
        private readonly IUnitOfWork _unitOfWork;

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
        /// <remarks>
        /// The dropdown offered chiefs and bound them to a <c>ChiefId</c> the village has no
        /// column for, while the council the village actually belongs to was never asked
        /// for - so every registration failed on the foreign key. It offers councils now,
        /// and the headman list is here too, since naming one creates the whole-village
        /// jurisdiction in the same save.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> CreateVillage()
        {
            await PopulateCreateListsAsync();

            return View();
        }

        /// <summary>
        /// Handles the submission of the village creation form.
        /// </summary>
        /// <param name="model">The data for the new village.</param>
        /// <returns>Redirects to village list on success, otherwise redisplays form with error.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateVillage(CreateVillageViewModel model, CancellationToken cancellationToken)
        {
            // Every return View(model) here needs the dropdowns rebuilt, or the redisplayed
            // form comes back with empty selects and the clerk cannot resubmit it.
            if (!ModelState.IsValid)
            {
                await PopulateCreateListsAsync();
                return View(model);
            }

            // The logo is optional. LogoUploader used to dereference model.LogoFile.FileName
            // with no null check, so creating a village without one threw a
            // NullReferenceException and the request 500'd -- every village created without
            // a logo failed.
            var logo = await LogoUploader(model);

            if (logo.IsError)
            {
                TempData["error"] = logo.Message;
                ModelState.AddModelError(nameof(model.LogoFile), logo.Message);
                await PopulateCreateListsAsync();
                return View(model);
            }

            var response = await _villageService.CreateVillageAsync(model, cancellationToken);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
                ModelState.AddModelError(string.Empty, response.Message ?? "An error occurred while creating the village.");
                await PopulateCreateListsAsync();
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
        /// <remarks>
        /// Both of this action's exits were broken, and nothing called it, so neither showed.
        /// <c>View(model)</c> on failure asked for an <c>UpdateVillage</c> view that does not
        /// exist, which is a 500; success redirected to <c>Index</c>, an action this
        /// controller does not have, which is a 404. It redirects to the village's own
        /// profile either way now, carrying the message, and the edit form on that profile
        /// finally gives it a caller.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateVillage(Guid id, UpdateVillageViewModel model, CancellationToken cancellationToken)
        {
            if (id == Guid.Empty)
            {
                TempData["error"] = "No village was identified.";
                return RedirectToAction(nameof(RetrieveVillages));
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m)));

                return RedirectToAction(nameof(VillageInformation), new { id });
            }

            var response = await _villageService.UpdateVillageAsync(id, model, cancellationToken);

            if (response.IsError)
            {
                _logger.LogWarning("Failed to update village with ID {VillageId}: {Error}", id, response.Message);
                TempData["error"] = response.Message;
            }
            else
            {
                TempData["success"] = "Village successfully updated.";
            }

            return RedirectToAction(nameof(VillageInformation), new { id });
        }

        /// <summary>
        /// Deactivates a village, keeping every record attached to it.
        /// </summary>
        /// <param name="id">The village's unique identifier.</param>
        /// <returns>A redirect back to the village list.</returns>
        /// <remarks>
        /// <c>DeleteVillageAsync</c> has existed with no caller, so there was no way to take
        /// a village out of use from any screen.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeactivateVillage(Guid id, CancellationToken cancellationToken)
        {
            var response = await _villageService.DeleteVillageAsync(id, cancellationToken);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
            }
            else
            {
                TempData["success"] = "Village deactivated. Its records have been retained.";
            }

            return RedirectToAction(nameof(RetrieveVillages), new { includeInactive = true });
        }

        /// <summary>
        /// Brings a deactivated village back into use.
        /// </summary>
        /// <param name="id">The village's unique identifier.</param>
        /// <returns>A redirect back to the village list.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReactivateVillage(Guid id, CancellationToken cancellationToken)
        {
            var response = await _villageService.ReactivateVillageAsync(id, cancellationToken);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
            }
            else
            {
                TempData["success"] = "Village reactivated.";
            }

            return RedirectToAction(nameof(RetrieveVillages), new { includeInactive = true });
        }

        /// <summary>
        /// Retrieves a list of all villages and displays them.
        /// </summary>
        /// <returns>The view displaying all villages.</returns>
        /// <param name="includeInactive">
        /// <c>true</c> to show deactivated villages as well, so one can be brought back.
        /// </param>
        /// <remarks>
        /// The result used to be copied field by field into a second
        /// <c>VillageViewModel</c> - the same type it already was. The copy dropped
        /// <c>HeadmanNames</c>, <c>Moto</c>, <c>Latitude</c> and <c>Longitude</c>, so the
        /// list screen could never show the headmen covering a village however hard it
        /// looked. The service's own result is passed through.
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> RetrieveVillages(bool includeInactive = false, CancellationToken cancellationToken = default)
        {
            ViewBag.IncludeInactive = includeInactive;

            var villages = await _villageService.GetAllVillagesAsync(includeInactive, cancellationToken);

            if (villages == null || !villages.Any())
            {
                _logger.LogInformation("No villages found.");
                TempData["error"] = "No villages available.";
                return View(new List<VillageViewModel>());
            }

            return View(villages.ToList());
        }

        /// <summary>
        /// Displays detailed information about a specific village.
        /// </summary>
        /// <param name="id">The unique identifier of the village.</param>
        /// <returns>The view displaying village details, or 404 if not found.</returns>
        [HttpGet]
        public async Task<IActionResult> VillageInformation(Guid id, CancellationToken cancellationToken)
        {
            var village = await _villageService.GetVillageAsync(id, cancellationToken);

            // The null check used to sit below the coordinate parsing, which dereferenced
            // village first - so a village that was not found threw a NullReferenceException
            // instead of returning the 404 the check was written to return.
            if (village == null)
            {
                _logger.LogWarning("Village with ID {VillageId} not found.", id);
                return NotFound("The requested village could not be found.");
            }

            // The chief name is already on the model: the service resolves it from the
            // council it eagerly loads. This action asked the database for it twice more -
            // once for the ViewBag and once for the model - and both calls dereferenced
            // village.TraditionalCouncil.ChiefId without a null check, so a village whose
            // council is missing, or filtered out by tenant isolation, threw rather than
            // rendering. The coordinate round trip through string and back was a no-op.
            ViewBag.ChiefNames = village.ChiefNames;

            ViewBag.TraditionalCouncilId = await GetCouncilSelectListAsync();

            return View(village);
        }

        [HttpGet]
        public async Task<IActionResult> GetVillagesByHeadsman(Guid headsmanId, CancellationToken cancellationToken)
        {
            var villages = await _villageService.GetVillagesByHeadsman(headsmanId, cancellationToken);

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

        /// <summary>
        /// Fills the dropdowns the create form needs.
        /// </summary>
        private async Task PopulateCreateListsAsync()
        {
            ViewBag.TraditionalCouncilId = await GetCouncilSelectListAsync();

            var headmen = await _unitOfWork.Headsmen.GetAllAsync<Headsman>(filter: h => h.IsActive);

            ViewBag.HeadsmenId = new SelectList(
                headmen.Select(h => new SelectListItem
                {
                    Value = h.Id.ToString(),
                    Text = $"{h.FullName} {h.LastName}".Trim(),
                }),
                "Value",
                "Text");
        }

        /// <summary>
        /// The councils a village can be registered under.
        /// </summary>
        private async Task<SelectList> GetCouncilSelectListAsync()
        {
            // Was loading Villages and Chief for a dropdown that shows neither.
            var councils = await _unitOfWork.TraditionalCouncil
                .GetAllAsync<Domain.Entities.TraditionalCouncil>(filter: c => c.IsActive);

            var items = councils.Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = string.IsNullOrWhiteSpace(c.Region) ? c.Name : $"{c.Name} | {c.Region}",
            });

            return new SelectList(items, "Value", "Text");
        }

        // GetPlaceName is gone.
        //
        // It called nominatim.openstreetmap.org on every single village profile view, with
        // .Result twice - a synchronous block on an async call, which is a thread-starvation
        // and deadlock risk - over a new HttpClient per request, with no timeout and no
        // caching. A slow or unreachable third party therefore hung the page.
        //
        // Worse than the mechanics: it sent the council's village coordinates to an outside
        // service every time anyone opened the screen, which is not something a page view
        // should do silently. The village's own coordinates and its Google Maps link were
        // already on the page, so nothing was lost by removing it.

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
