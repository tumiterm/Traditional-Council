// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/Jul/2025 18:49 PM
// Purpose:         Defines the TradeController.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Service.Trading;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Municipal;
using ForekBase.Domain.Entities.ViewModels.Trading;
using ForekBase.Web.UIHelper;
using ForekBase.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Threading;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Trade
{
    /// <summary>
    /// Controller for managing trading operations.
    /// </summary>
    public class TradeController : Controller
    {
        #region Private Fields
        public readonly IUnitOfWork _unitOfWork;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<TradeController> _logger;
        private readonly ITradingService _tradingService;
        private ICommunityMembersService _communityMembersService;
        private IWardService _wardService;
        private IServiceProviderService _serviceProvider;
        private IMunicipalityService _municipalityService;
        #endregion
        public TradeController(IUnitOfWork unitOfWork, IHttpContextAccessor contextAccessor, ILogger<TradeController> logger, ITradingService tradingService, ICommunityMembersService communityMembersService, IWardService wardService, IServiceProviderService serviceProvider, IMunicipalityService municipalityService)
        {
            _unitOfWork = unitOfWork;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _tradingService = tradingService;
            _communityMembersService = communityMembersService;
            _wardService = wardService;
            _serviceProvider = serviceProvider;
            _municipalityService = municipalityService;
        }

        /// <summary>
        /// Loads dropdown data for the Manage view.
        /// </summary>
        public async Task<IActionResult> Manage(CancellationToken cancellationToken)
        {
            try
            {
                var model = new ManageSelectViewModel
                {
                    Wards = await GetSelectListAsync(_wardService.GetWardsForSelectAsync(cancellationToken)),
                    CommunityMembers = await GetSelectListAsync(_communityMembersService.GetCommunityMembersForSelectAsync(cancellationToken)),
                    ServiceProviders = await GetSelectListAsync(_serviceProvider.GetServiceProvidersForSelectAsync(cancellationToken)),
                    Municipalities = await GetSelectListAsync(_municipalityService.GetMunicipalitiesForSelectAsync(cancellationToken)),
                    SpazaHawkerViewModel = new SpazaHawkerViewModel()
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while preparing Manage view data.");
                return View("Error");
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve all spaza/hawkers.
        /// </summary>
        /// <returns>A view displaying a list of all spaza/hawkers.</returns>
        public async Task<IActionResult> SpazaHawkerList()
        {
            try
            {
                var hawkers = await _tradingService.GetAllSpazaHawkersAsync();
                return View(hawkers);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve all spaza/hawkers service providers.");
                TempData["error"] = "An unexpected error occurred while retrieving spaza/hawkers service providers.";
                return View(Enumerable.Empty<SpazaHawkerViewModel>());
            }
        }

        /// <summary>
        /// Asynchronously retrieves a list of wards associated with the specified municipality
        /// and returns them as a JSON result.
        /// </summary>
        /// <param name="municipalityId">The unique identifier of the municipality.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a <see cref="JsonResult"/> with the list of wards.
        /// </returns>
        public async Task<IActionResult> GetWardsByMunicipality(Guid municipalityId)
        {
            var filteredWards = await _wardService.GetWardsByMunicipality(municipalityId);

            var wards = filteredWards
                        .OrderBy(w => w.Description)
                        .Select(w => new
                        {
                            Id = w.Id,
                            DisplayText = w.Description 
                        }).ToList();

            return Json(wards);
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new spaza/hawker trading application.
        /// </summary>
        /// <param name="spazaHawkerViewModel">The view model containing the application details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSpazaHawker(SpazaHawkerViewModel spazaHawkerViewModel)
        {
            try
            {
                var uploadResponse = await UploadSpazaHawkerDocumentsAsync(spazaHawkerViewModel);

                if(uploadResponse.IsError)
                {
                    TempData["error"] = uploadResponse.ErrorDescription;
                    return View(spazaHawkerViewModel);
                }

                var response = await _tradingService.AddSpazaHawkerAsync(spazaHawkerViewModel);

                if (response.IsError)
                {
                    _logger.LogError("Failed to process Trading Application: {ErrorMessage}", response.ErrorDescription);
                    TempData["error"] = response.ErrorDescription;
                    await RemoveSpazaHawkerDocumentsAsync(spazaHawkerViewModel);
                    return RedirectToAction("Manage", "Trade");
                }

                TempData["success"] = "Trading Application processed Successfully. A verification process will ensue and you will be notified in due time regarding the outcomes.";
                return RedirectToAction("Manage", "Trade");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while processing Trading Application.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                await RemoveSpazaHawkerDocumentsAsync(spazaHawkerViewModel);
                return RedirectToAction("Manage", "Trade");
            }
        }

        /// <summary>
        /// Handles the HTTP POST request to update an existing spaza/hawker.
        /// </summary>
        /// <param name="spazaHawkerViewModel">The view model containing the updated spaza/hawker details.</param>
        /// <returns>A redirect to the list view on success, or the edit view with errors on failure.</returns>
        [HttpPost]
        public async Task<IActionResult> UpdateSpazaHawker(SpazaHawkerViewModel spazaHawkerViewModel, eServiceProviderOperationStatus Status)
        {
            try
            {
                var response = await _tradingService.UpdateSpazaHawkerAsync(spazaHawkerViewModel, Status);
                if (response.IsError)
                {
                    _logger.LogError("Failed to update spaza/hawker: {ErrorMessage}", response.Message);
                    TempData["error"] = "Error: Update failed.";
                    return View(spazaHawkerViewModel);
                }

                TempData["success"] = "Spaza/hawker Successfully Updated.";
                return RedirectToAction(nameof(Manage));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while updating a spaza/hawker.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return RedirectToAction(nameof(Manage));
            }
        }

        #region Private Methods

        /// <summary>
        /// Uploads all required supporting documents for a Spaza Hawker application concurrently.
        /// </summary>
        /// <param name="spazaHawkerViewModel">The view model containing file properties and their corresponding file data.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating whether all file uploads were successful.
        /// If one or more uploads fail, the response will contain an appropriate error message.
        /// </returns>
        public async Task<ValidationResponse> UploadSpazaHawkerDocumentsAsync(SpazaHawkerViewModel spazaHawkerViewModel)
        {
            try
            {
                var uploadTasks = new List<Task<ValidationResponse>>
                {
                    FileOperations.UploadFileAsync(spazaHawkerViewModel, sh => sh.BankingConfirmationLetter, spazaHawkerViewModel.BankingConfirmationLetterFile, "Trade"),
                    FileOperations.UploadFileAsync(spazaHawkerViewModel, sh => sh.CIPCDocument, spazaHawkerViewModel.CIPCDocumentFile, "Trade"),
                    FileOperations.UploadFileAsync(spazaHawkerViewModel, sh => sh.LeaseAgreementOrDeed, spazaHawkerViewModel.LeaseAgreementOrDeedFile, "Trade"),
                    FileOperations.UploadFileAsync(spazaHawkerViewModel, sh => sh.SiteDevelopmentPlan, spazaHawkerViewModel.SiteDevelopmentPlanFile, "Trade"),
                    FileOperations.UploadFileAsync(spazaHawkerViewModel, sh => sh.TaxClearance, spazaHawkerViewModel.TaxClearanceFile, "Trade")
                };

                var results = await Task.WhenAll(uploadTasks);

                var failedUploads = results.Where(r => r.IsError).ToList();

                if (failedUploads.Any())
                {
                    var errorMessages = string.Join("; ", failedUploads.Select(r => r.Message));
                    return new ValidationResponse($"One or more files failed to upload: {errorMessages}");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while uploading Spaza Hawker documents.");
                return new ValidationResponse("An unexpected error occurred during file upload.");
            }
        }

        /// <summary>
        /// Removes all uploaded supporting documents for a Spaza Hawker application concurrently.
        /// </summary>
        /// <param name="spazaHawkerViewModel">The view model containing file properties and their corresponding file data.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating whether all file removal attempts were successful.
        /// If one or more uploads fail, the response will contain an appropriate error message.
        /// </returns>
        public async Task<ValidationResponse> RemoveSpazaHawkerDocumentsAsync(SpazaHawkerViewModel spazaHawkerViewModel)
        {
            try
            {
                var removalTasks = new List<Task<ValidationResponse>>
                {
                    FileOperations.RemoveFileAsync(spazaHawkerViewModel, sh => sh.BankingConfirmationLetter, "Trade"),
                    FileOperations.RemoveFileAsync(spazaHawkerViewModel, sh => sh.CIPCDocument, "Trade"),
                    FileOperations.RemoveFileAsync(spazaHawkerViewModel, sh => sh.LeaseAgreementOrDeed, "Trade"),
                    FileOperations.RemoveFileAsync(spazaHawkerViewModel, sh => sh.SiteDevelopmentPlan, "Trade"),
                    FileOperations.RemoveFileAsync(spazaHawkerViewModel, sh => sh.TaxClearance, "Trade")
                };

                var results = await Task.WhenAll(removalTasks);

                var failedRemovals = results.Where(r => r.IsError).ToList();

                if (failedRemovals.Any())
                {
                    var errorMessages = string.Join("; ", failedRemovals.Select(r => r.Message));
                    return new ValidationResponse($"One or more files failed to upload: {errorMessages}");
                }

                return new ValidationResponse();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while attempting to remove the Spaza Hawker documents.");
                return new ValidationResponse("An unexpected error occurred while attempting to remove the upload.");
            }
        }

        /// <summary>
        /// Converts a list of SelectDto into a list of SelectListItems for HTML dropdown rendering.
        /// </summary>
        private async Task<IEnumerable<SelectListItem>> GetSelectListAsync(Task<IEnumerable<SelectViewModel>> selectDtoTask)
        {
            var items = await selectDtoTask;

            return items.Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = x.DisplayText
            });
        }
        #endregion
    }
}
