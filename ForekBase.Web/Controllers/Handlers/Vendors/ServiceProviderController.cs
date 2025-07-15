// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    08/06/2025 19:03 PM
// Purpose:         Defines the ServiceProviderController 

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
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
        private readonly IWebHostEnvironment _hostEnvironment;

        #endregion

        /// <summary>
        /// Initializes a new instance of the ServiceProviderController class.
        /// </summary>
        /// <param name="serviceProviderService">The service for managing service provider data.</param>
        /// <param name="logger">The logger for recording controller events and errors.</param>
        public ServiceProviderController(IServiceProviderService serviceProviderService, ILogger<ServiceProviderController> logger, IWebHostEnvironment hostEnvironment)    
        {
            _serviceProviderService = serviceProviderService ?? throw new ArgumentNullException(nameof(serviceProviderService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _hostEnvironment = hostEnvironment;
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
                return PartialView("_ServiceProviderTablePartial", serviceProviders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all service providers.");
                TempData["error"] = "An unexpected error occurred while retrieving service providers.";
                return PartialView("_ServiceProviderTablePartial", Enumerable.Empty<ServiceProviderViewModel>());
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
        public IActionResult AddServiceProvider() => View();
        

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
                var uploadResponse = await UploadPermitAsync(serviceProviderViewModel);

                if (uploadResponse.IsError)
                {
                    TempData["error"] = "Error: Service Provider must upload have a valid operating license";
                    return RedirectToAction("ProjectInitiation", "Project");
                }
                var response = await _serviceProviderService.AddServiceProviderAsync(serviceProviderViewModel);

                if (response.IsError)
                {
                    _logger.LogError("Failed to add service provider: {ErrorMessage}", response.Message);
                    TempData["error"] = response.ErrorDescription;
                    return RedirectToAction("ProjectInitiation", "Project");
                }

                TempData["success"] = "Service Provider Successfully Registered. Please note that some providers will need a valid permit to operate";
                return RedirectToAction("ProjectInitiation", "Project");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a service provider.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction("ProjectInitiation", "Project");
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
        [HttpPost]
        public async Task<IActionResult> EditServiceProvider(ServiceProviderViewModel serviceProviderViewModel, eServiceProviderOperationStatus status)
        {
            if(status != eServiceProviderOperationStatus.Submitted)
            {
                serviceProviderViewModel.OperationalStatus = status;
            }

            try
            {
                var response = await _serviceProviderService.UpdateServiceProviderAsync(serviceProviderViewModel);
                if (response.IsError)
                {
                    _logger.LogError("Failed to update service provider: {ErrorMessage}", response.Message);
                    TempData["error"] = "Error: Update failed.";
                    return View(serviceProviderViewModel);
                }

                TempData["success"] = "Service Provider Successfully Updated.";
                return RedirectToAction(nameof(GetAllServiceProviders));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while updating a service provider.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return View(serviceProviderViewModel);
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
                    _logger.LogError("Failed to delete service provider: {ErrorMessage}", response.Message);
                    TempData["error"] = "Error: Deletion failed.";
                    return RedirectToAction(nameof(GetAllServiceProviders));
                }

                TempData["success"] = "Service Provider Successfully Deleted.";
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
        /// Uploads an a service provider permit by saving the provided file to the server.
        /// </summary>
        /// <param name="serviceProviderViewModel">The attachment to be uploaded, containing the file and associated metadata.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        private async Task<ValidationResponse> UploadPermitAsync(ServiceProviderViewModel serviceProviderViewModel)
        {
            if (serviceProviderViewModel.PermitFile == null || serviceProviderViewModel.PermitFile.Length == 0)
            {
                return new ValidationResponse("permit file is missing or empty.");
            }

            try
            {
                string wwwRootPath = _hostEnvironment.WebRootPath;

                string fileName = Path.GetFileNameWithoutExtension(serviceProviderViewModel.PermitFile.FileName);

                string extension = Path.GetExtension(serviceProviderViewModel.PermitFile.FileName);
                string originalFileName = Path.GetFileNameWithoutExtension(serviceProviderViewModel.PermitFile.FileName);

                string sanitizedFileName = Path.GetInvalidFileNameChars().Aggregate(originalFileName,
                (current, c) => current.Replace(c.ToString(), ""));

                serviceProviderViewModel.OperatingLicense = sanitizedFileName = sanitizedFileName + Guid.NewGuid() + extension;

                string path = Path.Combine(wwwRootPath + "/Logos/", sanitizedFileName);

                using (var fileStream = new FileStream(path, FileMode.Create))
                {
                    await serviceProviderViewModel.PermitFile.CopyToAsync(fileStream);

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
