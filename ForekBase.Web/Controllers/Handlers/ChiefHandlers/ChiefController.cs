// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/12/2025 14:13 PM
// Purpose:         Defines the ChiefController Class

#region Usings
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
#endregion

namespace ForekBase.Web.Controllers;
public class ChiefController : Controller
{
    #region Private Fields
    public readonly IUnitOfWork _unitOfWork;
    private readonly IHttpContextAccessor _contextAccessor;
    private readonly ILogger<ChiefController> _logger;
    private readonly IVillageService _villageService;
    #endregion

    /// <summary>
    /// Initializes a new instance of the <see cref="ChiefController"/> class.
    /// </summary>
    /// <param name="unitOfWork">The unit of work for database transactions.</param>
    /// <param name="contextAccessor">Provides access to the HTTP context.</param>
    /// <param name="logger">Logger instance for logging information.</param>
    public ChiefController(IUnitOfWork unitOfWork, IHttpContextAccessor contextAccessor, ILogger<ChiefController> logger, IVillageService villageService)
    {
        _unitOfWork = unitOfWork;
        _villageService = villageService;
        _contextAccessor = contextAccessor;
        _logger = logger;
    }

    /// <summary>
    /// Displays the index page.
    /// </summary>
    /// <returns>A view result for the index page.</returns>
    [HttpGet]
    public IActionResult Index() => View();

    /// <summary>
    /// Displays the registration page.
    /// </summary>
    /// <returns>A view result for the registration page.</returns>
    [HttpGet]
    public async Task<IActionResult> Register()
    {
        var villages = await _villageService.GetAllVillagesAsync();

        var list = villages.Select(v => new SelectListItem
        {
            Text = $"{v.Name} - Village",
            Value = v.Id.ToString()
        }).ToList();

        ViewBag.VillageList = list;

        return View();  
    }

    /// <summary>
    /// Registers a new Chief in the system.
    /// Validates the provided data, creates a new Chief entity, and saves it to the database.
    /// </summary>
    /// <param name="model">The ChiefViewModel containing data for the new Chief.</param>
    /// <returns>An IActionResult representing the result of the operation.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(ChiefViewModel model)
    {
        if (model == null)
        {
            LogError("Register method received a null model.");

            return BadRequest(new { Error = "Invalid chief data." });
        }

        //if (!ModelState.IsValid)
        //{
        //    LogError("Validation failed for ChiefViewModel.", ModelState);

        //    TempData["error"] = "Error: Validation Error";

        //    return View(model);
        //}

        try
        {
            var chief = MapToChiefEntity(model);

            await _unitOfWork.Chief.CreateEntityAsync(chief);

            var saveResult = await _unitOfWork.SaveChangesAsync();

            if (saveResult.IsError)
            {
                LogError("Failed to save Chief entity.", saveResult.Message);

                TempData["error"] = saveResult.Message;

                return BadRequest(new { Error = "Error: Unable to save chief." });
            }

            TempData["success"] = "Chief registered successfully.";

            return RedirectToAction(nameof(TraditionalLeaderDetails), new {chiefId = chief.Id});
        }
        catch (Exception ex)
        {
            LogCritical("An unexpected error occurred during Chief registration.", ex);

            TempData["error"] = "An unexpected error occurred. Please try again later.";

            return StatusCode(500, new { Error = "An unexpected error occurred." });
        }
    }

    /// <summary>
    /// Displays the details of a senior traditional leader (chief) based on the provided ID.
    /// </summary>
    /// <param name="chiefId">The unique identifier of the chief to retrieve.</param>
    /// <returns>
    /// An <see cref="IActionResult"/> containing the view with the chief's details, 
    /// or throws an exception if the chief is not found.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when the specified chief is not found in the database.
    /// </exception>
    [HttpGet]
    public async Task<IActionResult> TraditionalLeaderDetails(Guid chiefId)
    {
        Guard.AgainstEmptyGuid(chiefId, nameof(chiefId));

        var chief = await _unitOfWork.Chief.GetEntityAsync<Chief>(c => c.Id == chiefId);

        if(chief == null)
        {
            LogError($"Error: Senior Traditional Leader with Id:{chiefId} - Not Found!");
            throw new ArgumentNullException(nameof(chief));
        }

        return View(chief);
    }

    #region Private

    /// <summary>
    /// Logs an error message with optional additional context.
    /// </summary>
    /// <param name="message">The error message to log.</param>
    /// <param name="context">Optional additional context (e.g., ModelState or exception details).</param>
    private void LogError(string message, object context = null)
    {
         _logger.LogError(message, context);
    }

    /// <summary>
    /// Logs a critical error message with exception details.
    /// </summary>
    /// <param name="message">The critical error message to log.</param>
    /// <param name="exception">The exception to log.</param>
    private void LogCritical(string message, Exception exception)
    {
         _logger.LogCritical(exception, message);
    }

    /// <summary>
    /// Maps the ChiefViewModel to a Chief entity.
    /// </summary>
    /// <param name="model">The ChiefViewModel to map from.</param>
    /// <returns>A mapped Chief entity.</returns>
    private Chief MapToChiefEntity(ChiefViewModel model)
    {
        return new Chief
        {
            Name = model.Name,
            LastName = model.LastName,
            Gender = model.Gender,
            Id = Guid.NewGuid(),
            IDNumber = model.IDNumber,
            Tribe = model.Tribe,
            Biography = model.Biography,
            Title = model.Title,
            AppointmentStatus = model.AppointmentStatus,
            ClanName = model.ClanName,
            InstalledDate = model.InstalledDate,
            IsGovernmentRecognized = model.IsGovernmentRecognized,
            Lineage = model.Lineage,
            RecognitionDate = model.RecognitionDate,
            #region IEntity Properties
            ModifiedOn = DateTime.UtcNow,
            ModifiedBy = "Admin", 
            CreatedBy = "Admin",
            CreatedOn = DateTime.UtcNow,
            IsActive = true,
            Version = "1.0.0.0"
            #endregion
        };
    }

    #endregion

}
