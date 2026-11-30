// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 21:23 PM
// Purpose:         Defines the TraditionalCouncilController

#region Usings
using ForekBase.Application.Service.Fam;
using ForekBase.Application.Service;
using ForekBase.Web.Controllers.Handlers.FamilyHandler;
using Microsoft.AspNetCore.Mvc;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using ForekBase.Application.Service.TradCouncil;
using Microsoft.AspNetCore.Mvc.Rendering;
using AutoMapper;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using Microsoft.Extensions.Hosting;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Council
{
    /// <summary>
    /// Controller responsible for handling family-related operations,
    /// including creating TraditionalCouncil, searching, and retrieving TraditionalCouncils.
    /// </summary>
    public class TraditionalCouncilController : Controller
    {
        #region Private Fields
        private readonly ITraditionalCouncilService _councilService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<TraditionalCouncilController> _logger;
        private readonly IMapper _mapper;
        private readonly IWebHostEnvironment _hostEnvironment;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="TraditionalCouncilController"/> class.
        /// </summary>
        /// <param name="contextAccessor">Provides access to the current HTTP context.</param>
        /// <param name="logger">Logger instance for logging trad council controller events.</param>
        /// <param name="councilService">Service for retrieving and managing trad council-related data.</param>
        public TraditionalCouncilController(ITraditionalCouncilService councilService, IHttpContextAccessor contextAccessor, ILogger<TraditionalCouncilController> logger, IMapper mapper, IWebHostEnvironment hostEnvironment)
        {
            _councilService = councilService;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _mapper = mapper;
            _hostEnvironment = hostEnvironment;
        }

        /// <summary>
        /// Creates a new Traditional Council record.
        /// </summary>
        /// <param name="traditionalCouncilViewModel">The Traditional Council view model containing the details.</param>
        /// <returns>
        /// An <see cref="IActionResult"/> that represents the result of the create operation.
        /// Redirects to the list of Traditional Council  if successful; otherwise, returns the view with error messages.
        /// </returns> 
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterTraditionalCouncil(TraditionalCouncilViewModel traditionalCouncilViewModel) 
        {
            if (traditionalCouncilViewModel == null)
            {
                _logger.LogError("RegisterTraditionalCouncil method received a null model.");

                return BadRequest(new { Error = "Invalid Traditional Council data." });
            }

            // Every failure path here used to end in View(model). The form lives in a modal
            // on Configurations/InitialSetup, and there is no RegisterTraditionalCouncil
            // view, so each of them returned a 500 instead of the validation message it was
            // trying to show. They redirect back to the form now, carrying the message.
            if (!ModelState.IsValid)
            {
                var errors = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m)));

                _logger.LogWarning("Validation failed for Register Traditional Council: {Errors}", errors);

                TempData["error"] = string.IsNullOrWhiteSpace(errors) ? "Validation error." : errors;

                return RedirectToSetup();
            }

            var logoUploadResponse = await UploadLogoAsync(traditionalCouncilViewModel);

            // A logo is presentation, not identity: a failed upload used to throw and take
            // the whole registration down with it. Registration carries on without one.
            if (logoUploadResponse.IsError)
            {
                _logger.LogWarning("Logo upload failed for {Council}: {Reason}", traditionalCouncilViewModel.Name, logoUploadResponse.Message);
            }

            var response = await _councilService.AddTraditionalCouncilAsync(traditionalCouncilViewModel);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
                return RedirectToSetup();
            }

            // Only once the council is actually saved - told before the save, the message
            // would claim a council had been registered that the service then refused. One
            // message or the other, never both: the notification partial fires an alert per
            // key and the second would simply replace the first on screen.
            if (logoUploadResponse.IsError)
            {
                TempData["warning"] = $"The council was registered, but its logo was not saved: {logoUploadResponse.Message}";
            }
            else
            {
                TempData["success"] = "Traditional Council registered successfully!";
            }

            return RedirectToAction(nameof(TraditionalCouncilList));
        }

        /// <summary>
        /// Updates a council's identity: its names, references and geography.
        /// </summary>
        /// <param name="model">The posted identity fields.</param>
        /// <returns>A redirect back to the council's profile.</returns>
        /// <remarks>
        /// The service has had an update method since the beginning with nothing calling it,
        /// so a registered council could not be corrected at all. Status is not among the
        /// fields: it moves only through <see cref="SetStatus"/>.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTraditionalCouncil(TraditionalCouncilViewModel model)
        {
            if (model == null || model.Id == Guid.Empty)
            {
                TempData["error"] = "No council was identified.";
                return RedirectToAction(nameof(TraditionalCouncilList));
            }

            if (!ModelState.IsValid)
            {
                TempData["error"] = string.Join(" ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage)
                    .Where(m => !string.IsNullOrWhiteSpace(m)));

                return RedirectToAction(nameof(TraditionalCouncilDetail), new { id = model.Id });
            }

            var response = await _councilService.UpdateTraditionalCouncilAsync(model);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
            }
            else
            {
                TempData["success"] = "Council details updated.";
            }

            return RedirectToAction(nameof(TraditionalCouncilDetail), new { id = model.Id });
        }

        /// <summary>
        /// Activates, suspends or deactivates a council.
        /// </summary>
        /// <param name="id">The council's unique identifier.</param>
        /// <param name="status">The standing to move the council to.</param>
        /// <param name="reason">Why. Required when suspending or deactivating.</param>
        /// <returns>A redirect back to the council's profile.</returns>
        /// <remarks>
        /// Nothing is deleted. Suspension and deactivation are recorded against the council
        /// with a reason and a timestamp, and every village, plot, member and record under it
        /// is retained.
        /// </remarks>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetStatus(Guid id, eCouncilStatus status, string reason)
        {
            var response = await _councilService.SetStatusAsync(id, status, reason);

            if (response.IsError)
            {
                TempData["error"] = response.Message;
            }
            else
            {
                TempData["success"] = status switch
                {
                    eCouncilStatus.Active => "Council reactivated.",
                    eCouncilStatus.Suspended => "Council suspended.",
                    _ => "Council deactivated. Its historical records have been retained."
                };
            }

            return RedirectToAction(nameof(TraditionalCouncilDetail), new { id });
        }

        /// <summary>
        /// Sends the clerk back to the setup screen that holds the registration form.
        /// </summary>
        private IActionResult RedirectToSetup()
            => RedirectToAction("InitialSetup", "Configurations");

        /// <summary>
        /// Displays a list of Traditional Councils. If no data is found, a warning message is logged and a fallback message is displayed to the user.
        /// </summary>
        /// <returns>Returns a view displaying the list of traditional councils.</returns>
        [HttpGet]
        public async Task<IActionResult> TraditionalCouncilList()
        {
            try
            {
                var councilList = await _councilService.GetTraditionalCouncilsAsync();

                if (councilList == null || !councilList.Any())
                {
                    _logger.LogWarning("No TraditionalCouncils found.");
                    TempData["error"] = "No TraditionalCouncils available.";
                    return View(new List<TraditionalCouncilViewModel>());
                }

                return View(councilList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve traditional council list.");
                TempData["Error"] = "An error occurred while loading traditional councils.";
                return View(new List<TraditionalCouncilViewModel>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> TraditionalCouncilDetail(Guid id)
        {
            var council = await _councilService.GetTraditionalCouncilAsync(id);

            return View(council);
        }

        /// <summary>
        /// Uploads an a logo for the traditionalCouncil by saving the provided file to the server.
        /// </summary>
        /// <param name="traditionalCouncilViewModel">The attachment to be uploaded, containing the file and associated metadata.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task<ValidationResponse> UploadLogoAsync(TraditionalCouncilViewModel traditionalCouncilViewModel)
        {
            if (traditionalCouncilViewModel.LogoFile == null || traditionalCouncilViewModel.LogoFile.Length == 0)
            {
                return new ValidationResponse("Logo file is missing or empty.");
            }

            try
            {
                string wwwRootPath = _hostEnvironment.WebRootPath;

                string fileName = Path.GetFileNameWithoutExtension(traditionalCouncilViewModel.LogoFile.FileName);

                string extension = Path.GetExtension(traditionalCouncilViewModel.LogoFile.FileName);
                string originalFileName = Path.GetFileNameWithoutExtension(traditionalCouncilViewModel.LogoFile.FileName);

                string sanitizedFileName = Path.GetInvalidFileNameChars().Aggregate(originalFileName,
                (current, c) => current.Replace(c.ToString(), ""));

                traditionalCouncilViewModel.Logo = sanitizedFileName = sanitizedFileName + Guid.NewGuid() + extension;

                string path = Path.Combine(wwwRootPath + "/Logos/", sanitizedFileName);

                using (var fileStream = new FileStream(path, FileMode.Create))
                {
                    await traditionalCouncilViewModel.LogoFile.CopyToAsync(fileStream);

                    return new ValidationResponse();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to upload logo for traditiona-lCouncil.");
                return new ValidationResponse("An error occurred while uploading the logo.");
            }
        }
    }
}
