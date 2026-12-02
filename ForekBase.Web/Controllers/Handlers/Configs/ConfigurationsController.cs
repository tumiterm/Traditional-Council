// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    29/05/2025 16:10 PM
// Purpose:         Defines the ConfigurationsController

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Application.Service.TraditionalLeaders;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using TraditionalCouncil.Models;
using ForekBase.Domain.Entities.ViewModels.Municipal;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using ForekBase.Domain.Entities.ViewModels.Village;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Hosting;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Configs
{
    /// <summary>
    /// Controller responsible for managing system configuration tasks such as initial setup
    /// for traditional councils, municipalities, wards, chiefs, and headsmen.
    /// </summary>
    public class ConfigurationsController : Controller
    {
        #region Private Fields
        private readonly ITraditionalCouncilService _councilService;
        private readonly IMunicipalityService _municipalityService;
        private readonly IWardService _wardService;
        private readonly IHeadsmenService _headsmenService;
        private readonly ILogger<ConfigurationsController> _logger;

        /// <remarks>Was a public field, so any caller could reach the data layer through the controller.</remarks>
        private readonly IUnitOfWork _unitOfWork;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="ConfigurationsController"/> class.
        /// </summary>
        /// <param name="councilService">Service for managing traditional councils.</param>
        /// <param name="logger">Logger instance for logging activity and errors.</param>
        /// <param name="unitOfWork">Unit of work for shared data access.</param>
        /// <param name="municipalityService">Service for managing municipalities.</param>
        /// <param name="headsmenService">Service for managing headsmen.</param>
        /// <param name="wardService">Service for managing wards.</param>
        public ConfigurationsController(ITraditionalCouncilService councilService, ILogger<ConfigurationsController> logger, IUnitOfWork unitOfWork, IMunicipalityService municipalityService, IHeadsmenService headsmenService, IWardService wardService)
        {
            _councilService = councilService ?? throw new ArgumentNullException(nameof(councilService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
            _municipalityService = municipalityService ?? throw new ArgumentNullException(nameof(municipalityService));
            _headsmenService = headsmenService ?? throw new ArgumentNullException(nameof(headsmenService));
            _wardService = wardService ?? throw new ArgumentNullException(nameof(wardService));
        }

        /// <summary>
        /// Loads the Initial Setup view with the necessary reference data.
        /// </summary>
        /// <returns>The InitialSetup view populated with select lists.</returns>
        [HttpGet]
        public async Task<IActionResult> InitialSetup(CancellationToken cancellationToken)
        {
            try
            {
                // Read one after another on purpose: these all share one DbContext, which is
                // not thread-safe, so Task.WhenAll here would throw rather than go faster.
                var traditionalCouncils = await _councilService.GetTraditionalCouncilsAsync();
                var chiefs = await _unitOfWork.Chief.GetAllAsync<Chief>(
                    filter: c => c.IsActive, cancellationToken: cancellationToken);
                var municipalities = await _municipalityService.GetAllMunicipalities(cancellationToken: cancellationToken);
                var headsmen = await _headsmenService.GetHeadsmenAsync();
                var wards = await _wardService.GetAllWardsAsync(cancellationToken: cancellationToken);

                ViewBag.TraditionalCouncilId = CreateSelectList(traditionalCouncils,
                        c => c.Id.ToString(),
                        // Guarded: this is the council's municipality, and an unguarded
                        // dereference here throws the whole setup screen if one council's
                        // municipality is missing or not loaded.
                        c => $"{c.Name} | {c.Province} | <<{c.Municipality?.Name ?? "Unknown"}>>");

                ViewBag.ChiefId = CreateSelectList(chiefs,
                    c => c.Id.ToString(),
                    c => $"{c.Title} {c.Name} {c.LastName} <<Since {c.InstalledDate.ToShortDateString()}>>");

                ViewBag.MunicipalityId = CreateSelectList(municipalities,
                    c => c.Id.ToString(),
                    c => $"{c.Name} Municipality | {c.Province}");

                ViewBag.HeadsmenId = CreateSelectList(headsmen,
                    h => h.Id.ToString(),
                    h => $"{h.Title} {h.FullName} - {h.LastName}");

                // Reads MunicipalityName rather than walking into the Municipality entity,
                // which the ward view model no longer carries - a dropdown does not need an
                // entity graph, and an unguarded w.Municipality.Name threw the moment one
                // was not eagerly loaded. The ward number is in the label because the
                // description is optional and "Ward 5" repeats across municipalities.
                ViewBag.WardId = CreateSelectList(wards,
                    w => w.Id.ToString(),
                    w => $"Ward {w.Number}{(string.IsNullOrWhiteSpace(w.Description) ? string.Empty : $" - {w.Description}")}"
                         + $" | <<{w.MunicipalityName ?? "Unknown"} Municipality>>");

                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Initial Setup configuration view.");

                // The Error view takes an ErrorViewModel. Handing it an anonymous object
                // threw InvalidOperationException while rendering, so this catch - the one
                // place meant to turn a failure into a readable page - produced an unhandled
                // 500 of its own and the logged reason never reached the screen.
                TempData["error"] = "An error occurred while loading configuration setup.";

                return View("Error", new ErrorViewModel
                {
                    RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier,
                });
            }
        }

        #region Private Methods

        /// <summary>
        /// Generates a SelectList for dropdowns using a collection of items and selector functions.
        /// </summary>
        /// <typeparam name="T">The type of the items in the list.</typeparam>
        /// <param name="items">The source collection of items.</param>
        /// <param name="valueSelector">Function to extract the value field.</param>
        /// <param name="textSelector">Function to extract the display text.</param>
        /// <returns>A SelectList to be used in a dropdown.</returns>
        private static SelectList CreateSelectList<T>(IEnumerable<T> items,Func<T, string> valueSelector,Func<T, string> textSelector)
        {
            var selectListItems = items.Select(item => new SelectListItem
            {
                Value = valueSelector(item),
                Text = textSelector(item)
            });

            return new SelectList(selectListItems, "Value", "Text");
        }
        #endregion
    }
}
