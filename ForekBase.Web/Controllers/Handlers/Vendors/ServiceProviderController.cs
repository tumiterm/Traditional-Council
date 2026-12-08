// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    08/06/2025 19:03 PM
// Purpose:         Defines the ServiceProviderController 

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
using ForekBase.Application.Service.Community;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Municipal;
using ForekBase.Domain.Entities.ViewModels.Village;
using ForekBase.Web.Controllers.Handlers.VillageHandlers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Hosting;
using System.Globalization;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Vendors
{
    /// <summary>
    /// Controller for managing service provider operations.
    /// </summary>
    public class ServiceProviderController : Controller
    {
        #region Fields

        /// <summary>
        /// Logger for capturing controller-specific log entries.
        /// </summary
        private readonly ILogger<ServiceProviderController> _logger;

        /// <summary>
        /// Service for performing service provider-related business logic.
        /// </summary>
        private readonly IServiceProviderService _serviceProviderService;
        private readonly IVillageService _villageService;
        private readonly ICommunityMembersService _communityMembersService;
        private readonly IWebHostEnvironment _hostEnvironment;

        /// <summary>
        /// The folder under the web root that permits are written to.
        /// </summary>
        /// <remarks>
        /// Permits used to be written to <c>wwwroot/Logos</c>, alongside the council logos,
        /// which is a folder the static-file middleware serves. A folder of its own outside
        /// the served tree is the change that matters; see <see cref="UploadPermitAsync"/>.
        /// </remarks>
        private const string PermitFolder = "Permits";

        /// <summary>The largest permit this screen accepts, in bytes.</summary>
        private const long MaxPermitBytes = 5 * 1024 * 1024;

        /// <summary>
        /// The file types a permit may be.
        /// </summary>
        /// <remarks>
        /// The upload had no allow-list at all: the extension came off the posted file name
        /// and was concatenated onto the saved path, so a <c>.cshtml</c>, <c>.html</c> or
        /// <c>.svg</c> went in unchallenged. The accept attribute on the file input is a
        /// convenience for the person choosing a file and no part of the check.
        /// </remarks>
        private static readonly string[] PermittedExtensions =
            { ".pdf", ".jpg", ".jpeg", ".png", ".heic" };

        #endregion

        /// <summary>
        /// Initializes a new instance of the ServiceProviderController class.
        /// </summary>
        /// <param name="serviceProviderService">The service for managing service provider data.</param>
        /// <param name="villageService">The service supplying the villages a provider may be registered in.</param>
        /// <param name="communityMembersService">The service supplying the residents a provider may be owned by.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        /// <param name="hostEnvironment">The host environment, for the permit folder.</param>
        public ServiceProviderController(
            IServiceProviderService serviceProviderService,
            IVillageService villageService,
            ICommunityMembersService communityMembersService,
            ILogger<ServiceProviderController> logger,
            IWebHostEnvironment hostEnvironment)
        {
            _serviceProviderService = serviceProviderService ?? throw new ArgumentNullException(nameof(serviceProviderService));
            _villageService = villageService ?? throw new ArgumentNullException(nameof(villageService));
            _communityMembersService = communityMembersService ?? throw new ArgumentNullException(nameof(communityMembersService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _hostEnvironment = hostEnvironment ?? throw new ArgumentNullException(nameof(hostEnvironment));
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve all service providers.
        /// </summary>
        /// <returns>A view displaying a list of all service providers.</returns>
        [HttpGet]
        public async Task<IActionResult> GetAllServiceProviders()
        {
            try
            {
                var serviceProviders = await _serviceProviderService.GetAllServiceProvidersAsync();
                return View("_ServiceProviderTablePartial", serviceProviders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all service providers.");
                TempData["error"] = "An unexpected error occurred while retrieving service providers.";
                return View("_ServiceProviderTablePartial", Enumerable.Empty<ServiceProviderViewModel>());
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve a specific service provider by ID.
        /// </summary>
        /// <param name="id">The unique identifier of the service provider.</param>
        /// <returns>A view with the service provider details, or NotFound if the provider does not exist.</returns>
        [HttpGet]
        public async Task<IActionResult> GetServiceProviderById(Guid id)
        {
            try
            {
                var serviceProvider = await _serviceProviderService.GetServiceProviderByIdAsync(id);
                if (serviceProvider == null)
                {
                    _logger.LogWarning("Service provider with ID {Id} not found.", id);
                    return NotFound();
                }
                return View(serviceProvider);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve service provider with ID {Id}.", id);
                TempData["error"] = "An unexpected error occurred while retrieving the service provider.";
                return RedirectToAction(nameof(GetAllServiceProviders));
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to display the form for adding a new service provider.
        /// </summary>
        /// <returns>A view with a form to add a new service provider.</returns>
        public async Task<IActionResult> AddServiceProvider()
        {
            await PopulateSelectListsAsync();
            return View();
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new service provider.
        /// </summary>
        /// <param name="serviceProviderViewModel">The view model containing the service provider details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddServiceProvider(ServiceProviderViewModel serviceProviderViewModel)
        {
            try
            {
                // A permit is uploaded only when one was attached. This used to call the
                // upload unconditionally and treat "no file" as a failure, so EVERY
                // registration was refused without a permit - while the form called the field
                // "Optional" and the success message said only some providers need one. Three
                // places disagreed about the same rule; the form and the message were right.
                if (serviceProviderViewModel.PermitFile != null && serviceProviderViewModel.PermitFile.Length > 0)
                {
                    var uploadResponse = await UploadPermitAsync(serviceProviderViewModel);

                    if (uploadResponse.IsError)
                    {
                        TempData["error"] = uploadResponse.Message;
                        await PopulateSelectListsAsync();
                        return View(serviceProviderViewModel);
                    }
                }

                var response = await _serviceProviderService.AddServiceProviderAsync(serviceProviderViewModel);

                if (response.IsError)
                {
                    _logger.LogError("Failed to add service provider: {ErrorMessage}", response.Message);
                    TempData["error"] = response.Message;

                    // Back to the form with what was typed, rather than to the register with
                    // the work lost. The refusals here are correctable - a duplicate name, a
                    // village that is not this user's - so losing the form is the wrong answer.
                    await PopulateSelectListsAsync();
                    return View(serviceProviderViewModel);
                }

                TempData["success"] = "Service Provider Successfully Registered. Please note that some providers will need a valid permit to operate";
                return RedirectToAction(nameof(GetAllServiceProviders));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a service provider.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(GetAllServiceProviders));
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to display the edit form for an existing service provider.
        /// </summary>
        /// <param name="id">The unique identifier of the service provider to edit.</param>
        /// <returns>A view with the service provider details for editing, or NotFound if not found.</returns>
        [HttpGet]
        public async Task<IActionResult> EditServiceProvider(Guid id)
        {
            try
            {
                var serviceProvider = await _serviceProviderService.GetServiceProviderByIdAsync(id);
                if (serviceProvider == null)
                {
                    _logger.LogWarning("Service provider with ID {Id} not found for editing.", id);
                    return NotFound();
                }

                await PopulateSelectListsAsync();
                return View(serviceProvider);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve service provider with ID {Id} for editing.", id);
                TempData["error"] = "An unexpected error occurred while retrieving the service provider.";
                return RedirectToAction(nameof(GetAllServiceProviders));
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to update an existing service provider.
        /// </summary>
        /// <param name="serviceProviderViewModel">The view model containing the updated service provider details.</param>
        /// <returns>A redirect to the list view on success, or the edit view with errors on failure.</returns>
        /// <remarks>
        /// Antiforgery is not declared here because <c>AutoValidateAntiforgeryTokenAttribute</c>
        /// is registered globally in <c>Program.cs</c> and covers every unsafe verb. The two
        /// explicit attributes elsewhere in this controller are redundant with it and left
        /// alone.
        /// </remarks>
        [HttpPost]
        public async Task<IActionResult> EditServiceProvider(ServiceProviderViewModel serviceProviderViewModel)
        {
            try
            {
                // A replacement permit, where one was attached. Without this the edit screen
                // could show a permit field that did nothing.
                if (serviceProviderViewModel.PermitFile != null && serviceProviderViewModel.PermitFile.Length > 0)
                {
                    var uploadResponse = await UploadPermitAsync(serviceProviderViewModel);

                    if (uploadResponse.IsError)
                    {
                        TempData["error"] = uploadResponse.Message;
                        await PopulateSelectListsAsync();
                        return View(serviceProviderViewModel);
                    }
                }
                else
                {
                    // Nothing attached means keep the stored permit. The service only assigns
                    // the column when this carries a value, and clearing it here makes that
                    // explicit rather than relying on the form not to post one.
                    serviceProviderViewModel.OperatingLicense = null;
                }

                var response = await _serviceProviderService.UpdateServiceProviderAsync(serviceProviderViewModel);
                if (response.IsError)
                {
                    _logger.LogError("Failed to update service provider: {ErrorMessage}", response.Message);

                    // The reason, not "Update failed." Every refusal the service makes here is
                    // one a person can act on - the name is taken, the village is not theirs,
                    // the provider is gone - and all of them read the same before.
                    TempData["error"] = response.Message;
                    await PopulateSelectListsAsync();
                    return View(serviceProviderViewModel);
                }

                TempData["success"] = "Service Provider Successfully Updated.";
                return RedirectToAction(nameof(GetAllServiceProviders));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while updating a service provider.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                await PopulateSelectListsAsync();
                return View(serviceProviderViewModel);
            }
        }

        /// <summary>
        /// Hands out a provider's stored permit.
        /// </summary>
        /// <param name="id">The provider whose permit is wanted.</param>
        /// <returns>The file, or NotFound.</returns>
        /// <remarks>
        /// <para>
        /// The register's permit link pointed at <c>DownloadMedicalCert</c>, an action that
        /// does not exist on this controller and never has, so every permit link on the
        /// screen was a 404. The name came from the death-report screen.
        /// </para>
        /// <para>
        /// It takes the provider's identifier, not the file name the old link passed. A file
        /// name in the query string is a path the caller chooses: a provider's permit is
        /// looked up through the provider, so the council filter decides what can be asked
        /// for, and the stored name never leaves the server. The name on disk is also checked
        /// for a separator and an allowed extension before it is used, because a row written
        /// by the earlier code holds whatever was posted then.
        /// </para>
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> DownloadPermit(Guid id)
        {
            try
            {
                var provider = await _serviceProviderService.GetServiceProviderByIdAsync(id);

                if (provider == null || string.IsNullOrWhiteSpace(provider.OperatingLicense))
                {
                    return NotFound();
                }

                var storedName = provider.OperatingLicense;

                if (storedName.IndexOfAny(new[] { '/', '\\' }) >= 0
                    || storedName.Contains("..")
                    || !PermittedExtensions.Contains(Path.GetExtension(storedName).ToLowerInvariant()))
                {
                    _logger.LogWarning(
                        "Refused to serve the permit of service provider {Id}: the stored name is not a permit file name.",
                        id);

                    return NotFound();
                }

                var path = Path.Combine(_hostEnvironment.ContentRootPath, "Uploads", PermitFolder, storedName);

                if (!System.IO.File.Exists(path))
                {
                    // Expected for any provider registered before the permit folder moved out
                    // of wwwroot, and for the seeded demo rows, which name a permit they have
                    // no file for.
                    _logger.LogInformation("The permit file for service provider {Id} is not on disk.", id);
                    return NotFound();
                }

                var contentType = Path.GetExtension(storedName).ToLowerInvariant() switch
                {
                    ".pdf" => "application/pdf",
                    ".png" => "image/png",
                    ".heic" => "image/heic",
                    _ => "image/jpeg",
                };

                var downloadName = $"permit-{provider.Name}{Path.GetExtension(storedName)}";

                return PhysicalFile(path, contentType, downloadName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to serve the permit of service provider {Id}.", id);
                TempData["error"] = "An unexpected error occurred while retrieving the permit.";
                return RedirectToAction(nameof(GetAllServiceProviders));
            }
        }

        /// <summary>
        /// Sets a provider's operational status from the register's dropdown.
        /// </summary>
        /// <param name="id">The provider whose status is changing.</param>
        /// <param name="status">The status chosen.</param>
        /// <returns>An empty 200 on success, or the refusal as plain text.</returns>
        /// <remarks>
        /// <para>
        /// The dropdown used to post to <see cref="EditServiceProvider(ServiceProviderViewModel)"/>,
        /// which takes a whole provider, with nothing in the body but an identifier and a
        /// status. It worked only because that action discarded what it was sent; see the
        /// remarks on the service method.
        /// </para>
        /// <para>
        /// It answers with status codes and text rather than TempData and a redirect, because
        /// the caller is a <c>fetch</c> that updates the chip in place. The old caller treated
        /// any 200 as success, and a redirect to the register is a 200 after the fetch follows
        /// it - so a refusal showed as a changed chip and the real status appeared only on the
        /// next reload.
        /// </para>
        /// </remarks>
        [HttpPost]
        public async Task<IActionResult> SetOperationalStatus(Guid id, eServiceProviderOperationStatus status)
        {
            // A value the binder could not turn into a status arrives here as the enum's
            // default - Submitted - and not as the value that was posted. The service's
            // Enum.IsDefined check never sees it, so posting status=9999 silently put the
            // provider back to Submitted and answered 200. Found over HTTP; the unit test
            // calls the service directly with a cast, which does reach that check, so the
            // test suite could not have found it. Both guards stay: this one for what the
            // binder rejects, the service's for a caller that is not this action.
            if (!ModelState.IsValid)
            {
                _logger.LogInformation("Status change refused: the posted status could not be read.");
                return BadRequest("That is not an operational status.");
            }

            try
            {
                var response = await _serviceProviderService.SetOperationalStatusAsync(id, status);

                if (response.IsError)
                {
                    _logger.LogError("Failed to set the status of service provider {Id}: {ErrorMessage}", id, response.Message);
                    return BadRequest(response.Message);
                }

                return Ok();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while setting the status of service provider {Id}.", id);
                return StatusCode(500, "An unexpected error occurred. Please try again.");
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to delete a service provider.
        /// </summary>
        /// <param name="id">The unique identifier of the service provider to delete.</param>
        /// <returns>A redirect to the list view on success, or NotFound if the provider does not exist.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteServiceProvider(Guid id)
        {
            try
            {
                var serviceProvider = await _serviceProviderService.GetServiceProviderByIdAsync(id);
                if (serviceProvider == null)
                {
                    _logger.LogWarning("Service provider with ID {Id} not found for deletion.", id);
                    return NotFound();
                }

                var response = await _serviceProviderService.DeleteServiceProviderAsync(serviceProvider);
                if (response.IsError)
                {
                    _logger.LogError("Failed to deactivate service provider: {ErrorMessage}", response.Message);
                    TempData["error"] = response.Message;
                    return RedirectToAction(nameof(GetAllServiceProviders));
                }

                // Deactivated, not deleted - the record stays, because a burial record points
                // at its undertaker and a project at its subcontractor. Saying "Deleted" when
                // the row is still there is how nobody noticed that the old delete did nothing
                // at all.
                TempData["success"] = "Service Provider Successfully Deactivated. Its record is kept for the work already linked to it.";
                return RedirectToAction(nameof(GetAllServiceProviders));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while deleting service provider with ID {Id}.", id);
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(GetAllServiceProviders));
            }
        }

        #region Private
        /// <summary>
        /// Saves an attached permit and records its stored file name on the view model.
        /// </summary>
        /// <param name="serviceProviderViewModel">The posted form, carrying the file.</param>
        /// <returns>A <see cref="ValidationResponse"/> saying whether the file was accepted.</returns>
        /// <remarks>
        /// <para>
        /// What this accepted before: any extension, any size, written into
        /// <c>wwwroot/Logos</c>. Three separate problems.
        /// </para>
        /// <para>
        /// <b>The extension.</b> It was taken off the posted file name and concatenated onto
        /// the saved name, so the stored file kept whatever type the uploader chose. Written
        /// into a served folder, a <c>.html</c> or <c>.svg</c> permit is a page on the
        /// council's own origin, which is where its session cookie lives. The allow-list is
        /// checked against <see cref="PermittedExtensions"/> and the saved name is built from
        /// a new identifier plus that checked extension, so nothing of the uploader's naming
        /// survives into the path.
        /// </para>
        /// <para>
        /// <b>The size.</b> There was no limit here, so the only limit was Kestrel's
        /// request-body default - a permit could be tens of megabytes of the council's disk,
        /// uploaded repeatedly.
        /// </para>
        /// <para>
        /// <b>The folder.</b> <c>wwwroot/Logos</c> is inside the web root and served by the
        /// static-file middleware to anybody who guesses a name, signed in or not. A permit
        /// is a business document of one provider, so it goes outside the web root and is
        /// handed out by an action that can check who is asking. Nothing serves these files
        /// yet, which is a gap rather than a leak: the register's download link points at an
        /// action that does not exist. Recorded as the next piece of this slice.
        /// </para>
        /// <para>
        /// The folder is created if it is missing. It was not before, so on a clean checkout
        /// the very first upload threw <c>DirectoryNotFoundException</c> and was reported as
        /// "An error occurred while uploading the logo" - the error text, like the log
        /// message, was about a municipality's logo, which this has never been.
        /// </para>
        /// </remarks>
        private async Task<ValidationResponse> UploadPermitAsync(ServiceProviderViewModel serviceProviderViewModel)
        {
            var permit = serviceProviderViewModel.PermitFile;

            if (permit == null || permit.Length == 0)
            {
                return new ValidationResponse("The permit file is missing or empty.");
            }

            if (permit.Length > MaxPermitBytes)
            {
                return new ValidationResponse(
                    $"That permit is {permit.Length / (1024 * 1024)} MB. The largest accepted is "
                    + $"{MaxPermitBytes / (1024 * 1024)} MB.");
            }

            var extension = Path.GetExtension(permit.FileName)?.ToLowerInvariant();

            if (string.IsNullOrEmpty(extension) || !PermittedExtensions.Contains(extension))
            {
                return new ValidationResponse(
                    "A permit must be a PDF or a photograph (" + string.Join(", ", PermittedExtensions) + ").");
            }

            try
            {
                // Outside the web root on purpose - see the remarks.
                var folder = Path.Combine(_hostEnvironment.ContentRootPath, "Uploads", PermitFolder);

                Directory.CreateDirectory(folder);

                // The stored name is ours entirely: an identifier and the checked extension.
                // Nothing of the posted file name reaches the path, so there is no sanitising
                // to get wrong and no directory separator to traverse with.
                var storedName = Guid.NewGuid().ToString("N") + extension;

                var path = Path.Combine(folder, storedName);

                using (var fileStream = new FileStream(path, FileMode.CreateNew))
                {
                    await permit.CopyToAsync(fileStream);
                }

                serviceProviderViewModel.OperatingLicense = storedName;

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save the permit for service provider {Name}.", serviceProviderViewModel.Name);
                return new ValidationResponse("An error occurred while saving the permit. Please try again.");
            }
        }

        /// <summary>
        /// Fills the village and owner lists the registration and edit forms choose from.
        /// </summary>
        /// <remarks>
        /// Both lists come from the services, so both are already confined to what this user
        /// may see: a clerk of one council is offered that council's villages and that
        /// council's residents and no others. The service refuses anything else anyway - the
        /// list is a convenience, not the control.
        /// </remarks>
        private async Task PopulateSelectListsAsync()
        {
            var villages = await _villageService.GetAllVillagesAsync();
            var members = await _communityMembersService.GetCommunityMembersForSelectAsync();

            ViewBag.VillageId = CreateSelectList(
                villages,
                v => v.Id.ToString(),
                v => $"({v.Code}) - {v.Name}");

            ViewBag.CommunityMemberId = CreateSelectList(
                members,
                cm => cm.Id.ToString(),
                cm => cm.DisplayText);
        }

        /// <summary>
        /// Builds a select list from a sequence, a value selector and a text selector.
        /// </summary>
        private static SelectList CreateSelectList<T>(
            IEnumerable<T> items,
            Func<T, string> valueSelector,
            Func<T, string> textSelector)
        {
            var selectListItems = (items ?? Enumerable.Empty<T>())
                .Select(item => new SelectListItem
                {
                    Value = valueSelector(item),
                    Text = textSelector(item),
                })
                .ToList();

            return new SelectList(selectListItems, "Value", "Text");
        }
        #endregion
    }
}
