// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/04/2025 18:30 PM
// Purpose:         Defines the CommunityMemberController Class

#region Usings
using AutoMapper.Execution;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
using ForekBase.Application.Service.Burial;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Municipal;
using ForekBase.Application.Service.Opportunitys;
using ForekBase.Application.Service.Projects;
using ForekBase.Application.Service.TradCouncil;
using ForekBase.Application.Service.TraditionalLeaders;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Community;
using ForekBase.Domain.Entities.ViewModels.Council;
using ForekBase.Domain.Entities.ViewModels.Projects;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using ForekBase.Domain.Entities.ViewModels.Village;
using ForekBase.Web.ReportConfigs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Diagnostics.Metrics;
using System.Reflection;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Community
{
    /// <summary>
    /// Controller responsible for handling community members-related operations,
    /// including creating community members, searching, and retrieving community members by village.
    /// </summary>
    public class CommunityMemberController : Controller
    {
        #region Private Fields
        private readonly ICommunityMembersService _context;
        private readonly IWardService _wardService;
        private readonly IVillageService _villageService;
        private readonly ICommunityMemberOpportunityService _communityMemberOpportunityService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<CommunityMemberController> _logger;
        private readonly IPdfService _pdfService;
        private readonly IProjectService _projectService;
        private readonly ITraditionalCouncilService _traditionalCouncilService;
        private readonly IDeathReportService _deathReportService;
        private readonly IBurialSiteService _burialSiteService;
        private readonly IServiceProviderService _serviceProviderService;
        private readonly IBeneficiaryService _beneficiaryService;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityMemberController"/> class.
        /// </summary>
        /// <param name="context">Service for managing community members-related operations.</param>
        /// <param name="contextAccessor">Provides access to the current HTTP context.</param>
        /// <param name="logger">Logger instance for logging family controller events.</param>
        public CommunityMemberController(ICommunityMembersService context, IHttpContextAccessor contextAccessor, ILogger<CommunityMemberController> logger, IWardService wardService, IVillageService villageService, ICommunityMemberOpportunityService communityMemberOpportunityService, IPdfService pdfService, ITraditionalCouncilService traditionalCouncilService, IProjectService projectService, IDeathReportService deathReportService, IBurialSiteService burialSiteService, IServiceProviderService serviceProviderService, IBeneficiaryService beneficiaryService)
        {
            _context = context;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _wardService = wardService;
            _villageService = villageService;
            _communityMemberOpportunityService = communityMemberOpportunityService;
            _pdfService = pdfService;
            _traditionalCouncilService = traditionalCouncilService;
            _projectService = projectService;
            _deathReportService = deathReportService;
            _burialSiteService = burialSiteService;
            _serviceProviderService = serviceProviderService;
            _beneficiaryService = beneficiaryService;
        }

        /// <summary>
        /// Displays the community member search view.
        /// </summary>
        /// <returns>The search view for community members.</returns>
        public IActionResult SearchCommunityMember() => View();

        /// <summary>
        /// Displays the form for registering a new community member.
        /// Fetches ward and village data to populate dropdowns.
        /// </summary>
        /// <returns>The registration view with populated dropdowns.</returns>
        [HttpGet]
        public async Task<IActionResult> RegisterCommunityMember()
        {
            try
            {
                var wards = await _wardService.GetAllWardsAsync();
                var villages = await _villageService.GetAllVillagesAsync();

                if (wards == null || villages == null)
                {
                    _logger.LogWarning("Error: something went wrong...");
                    throw new Exception("Error: something went wrong...");
                }

                ViewBag.WardId = CreateSelectList(wards,
                w => w.Id.ToString(),
                w => $"{w.Description} <<{w.Municipality.Name}>>");

                ViewBag.VillageId = CreateSelectList(villages,
                v => v.Id.ToString(),
                v => $"{v.Code} - {v.Name} | Headsmen: {v.Headsmen.LastName} {v.Headsmen.LastName}");
            }
            catch (Exception)
            {
                throw;
            }
            return View();
        }

        /// <summary>
        /// Handles the submission of the community member registration form.
        /// Validates the model, logs errors, and attempts to register the member.
        /// </summary>
        /// <param name="model">The community member data submitted by the form.</param>
        /// <returns>
        /// Redirects to the list of members on success, or returns the same view with validation errors or error messages.
        /// </returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterCommunityMember(CommunityMemberViewModel model)
        {
            if (model == null)
            {
                _logger.LogError("{Method} received a null model.", nameof(RegisterCommunityMember));
                return BadRequest(new { Error = "Missing or invalid community member data." });
            }

            //if (!ModelState.IsValid)
            //{
            //    var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
            //    _logger.LogError("Validation failed for community member registration. Errors: {Errors}", string.Join(", ", errors));
            //    TempData["error"] = "Error: Validation Error";
            //    return View(model);
            //}

            try
            {
                var response = await _context.AddCommunityMemberAsync(model);

                if (response.IsError)
                {
                    TempData["error"] = response.Message;
                    ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while registering the community member."); return View(model);
                }

                TempData["success"] = "Member registered successfully!";
                return RedirectToAction(nameof(GetCommunityMembers));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while registering the community member.");
                TempData["error"] = "An unexpected error occurred. Please try again later.";
                return View(model);
            }
        }

        /// <summary>
        /// Retrieves and displays a list of all registered community members.
        /// </summary>
        /// <returns>A view containing the list of community members.</returns>
        public async Task<IActionResult> GetCommunityMembers()
        {
            var commityMembers = await _context.GetAllCommunityMembersAsync();

            return View(commityMembers);
        }

        /// <summary>
        /// Downloads the burial certificate for a given community member ID.
        /// </summary>
        /// <param name="id">The unique identifier of the community member.</param>
        /// <returns>An <see cref="IActionResult"/> rendering the burial certificate view.</returns>
        /// <exception cref="ArgumentException">Thrown when the ID is empty or data retrieval fails.</exception>
        [HttpGet]
        public async Task<IActionResult> DownloadBurialCertificate(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            var deathReport = await _deathReportService.GetDeathReportByCommunityMemberIdAsync(id);
            Guard.AgainstNull(deathReport, nameof(deathReport));

            var burialSiteId = deathReport.BurialRecord?.BurialSiteId ?? Guid.Empty;
            Guard.AgainstEmptyGuid(burialSiteId, nameof(burialSiteId));

            var burialSite = await _burialSiteService.GetBurialSiteByIdAsync(burialSiteId);
            Guard.AgainstNull(burialSite, nameof(burialSite));

            var traditionalCouncil = await _traditionalCouncilService.GetTraditionalCouncilByVillageIdAsync(deathReport.CommunityMember.VillageId);
            Guard.AgainstNull(traditionalCouncil, nameof(traditionalCouncil));

            var village = traditionalCouncil.Villages
                .FirstOrDefault(v => v.Id == deathReport.CommunityMember.VillageId);
            Guard.AgainstNull(village, nameof(village));

            var serviceProviderId = burialSite.BurialRecord?.ServiceProvidersId ?? Guid.Empty;
            Guard.AgainstEmptyGuid(serviceProviderId, nameof(serviceProviderId));

            var funeralServices = await _serviceProviderService.GetServiceProviderByIdAsync(serviceProviderId);
            Guard.AgainstNull(funeralServices, nameof(funeralServices));

            var certificate = new BurialCertificateViewModel
            {
                DateOfDeath = deathReport.DateOfDeath,
                DeceasedName = $"{deathReport.CommunityMember.Title} {deathReport.CommunityMember.FullName} {deathReport.CommunityMember.LastName}",
                BurialDate = deathReport.BurialDate,
                IDNumber = deathReport.CommunityMember.IDNumber,
                BurialType = deathReport.BurialRecord.BurialType.ToString(),
                CemeteryName = burialSite.Cemetery?.Name,
                FuneralServiceProvider = funeralServices.Name,
                PlotNumber = burialSite.PlotNumber,
                TribalAuthority = village.TraditionalCouncil?.Name,
                VillageName = village.Name,
                TribalLogo = village.TraditionalCouncil?.Logo,
                //MunicipalityLogo = village?.TraditionalCouncil.Municipality.Logo
            };

            //RenderHtmlAsPdfUA

            var pdf = await _pdfService.RenderViewToPdfAsync(nameof(GetBurialCertificate), certificate);
            return File(pdf, "application/pdf", $"{certificate.DeceasedName}BurialCertificate.pdf");
        }

        /// <summary>
        /// Retrieves the burial certificate view.
        /// </summary>
        /// <returns>
        /// An IActionResult that renders the burial certificate view with a new BurialCertificateViewModel.
        /// </returns>
        public IActionResult GetBurialCertificate()
        {
            return View(new BurialCertificateViewModel());
        }

        /// <summary>
        /// Displays the employment confirmation view with pre-filled sample data.
        /// </summary>
        /// <returns>An <see cref="IActionResult"/> that renders the employment confirmation view.</returns>
        public IActionResult EmploymentConfirmation()
        {
            var model = new EmploymentConfirmationViewModel
            {
                //CommunityMemberId = 1,
                FullName = "Itu Mokoena",
                IdNumber = "8001015009087",
                StreetLine1 = "123 Village Street",
                Village = "Lekoa Village",
                ProjectName = "Community Clean-Up 2025",
                Position = "Cleaner",
                StartDate = DateTime.Now,
                SignedBy = "Chief Maphosa",
                PositionTitle = "Village Head"
            };
            return View(model);
        }

        /// <summary>
        /// Displays the proof of residence view with an empty model.
        /// </summary>
        /// <returns>An <see cref="IActionResult"/> that renders the proof of residence view.</returns>
        public IActionResult GetProofOfResidence()
        {
            CommunityMemberResidenceLetterViewModel model = new();
            return View(model);
        }

        /// <summary>
        /// Generates and returns a PDF document confirming employment for a specific community member.
        /// </summary>
        /// <param name="id">The unique identifier of the community member.</param>
        /// <returns>
        /// A PDF file containing the employment confirmation letter for the specified community member.
        /// If the member is not found or has no associated opportunities, returns a <see cref="BadRequestResult"/>.
        /// </returns>
        /// <remarks>
        /// This method retrieves the relevant community member, their associated village, traditional council,
        /// project details, and their most recent assigned opportunity. It then generates a PDF confirmation letter
        /// using this data and returns it as a downloadable file.
        /// </remarks>
        /// <exception cref="ArgumentException">Thrown if the provided <paramref name="id"/> is an empty GUID.</exception>
        /// <exception cref="ArgumentNullException">Thrown if any of the required data (community member, traditional council, project, or village) is not found.</exception>
        public async Task<IActionResult> DownloadEmploymentConfirmationPdf(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            var member = await _context.GetCommunityMemberByIdAsync(id);

            Guard.AgainstNull(member, nameof(member));

            var traditionalCouncil = await GetTraditionalCouncil(member.Village.TraditionalCouncilId);

            Guard.AgainstNull(traditionalCouncil, nameof(traditionalCouncil));

            var assignedOpps = await _communityMemberOpportunityService.GetOpportunityByCommunityMemberIdAsync(id);

            var primaryOpp = assignedOpps.OrderByDescending(o => o.Opportunity.StartDate).FirstOrDefault();

            if (assignedOpps == null || !assignedOpps.Any())
            {
                _logger.LogWarning("No assigned opportunities for member ID {Id}", id);
                return BadRequest("The member has no associated opportunities.");
            }

            var project = await GetProject(primaryOpp.Opportunity.ProjectId);

            Guard.AgainstNull(project, nameof(project));

            var village = await GetVillage(member.VillageId);

            Guard.AgainstNull(village, nameof(village));

            var model = new EmploymentConfirmationViewModel
            {
                CommunityMemberId = id,
                FullName = $"{member.Title} {member.FullName} {member.LastName}",
                IdNumber = member.IDNumber,
                StreetLine1 = member.StreetLine,
                StreetLine2 = string.IsNullOrEmpty(member.City) ? member.Suburb : member.City,
                Village = $"({village.Code}) - {village.Name}",
                OpportunityName = primaryOpp.Opportunity?.Name ?? "N/A",
                Position = primaryOpp.Role ?? "N/A",
                StartDate = primaryOpp.Opportunity.StartDate,
                EndDate = primaryOpp.Opportunity.EndDate,
                SignedBy = $"{traditionalCouncil.Chief.Title} {traditionalCouncil.Chief.Name} {traditionalCouncil.Chief.LastName}",
                PositionTitle = "Traditional Leader",
                TraditionalCouncil = village.TraditionalCouncil.Name.Replace("Traditional Council",""),
                Headsmen = $"{village.Headsmen.Title} {village.Headsmen.FullName} {village.Headsmen.LastName}",
                PostalCode = member.PostalCode,
                Province = member.Province.ToString(),
                ProjectManagerContact = project.ProjectManagerCellphone,
                ProjectManagerName = project.ProjectManager,
                ImplementingAgency = project.ImplementingAgency,
                ProjectName = project.Name,
            };

            var pdf = await _pdfService.RenderViewToPdfAsync("EmploymentConfirmation", model);
            return File(pdf, "application/pdf", $"{member.FullName}{member.LastName}OpportunityLetter.pdf");
        }

        /// <summary>
        /// Retrieves and returns detailed information about a specific community member, including their assigned opportunities.
        /// </summary>
        /// <param name="id">The unique identifier of the community member.</param>
        /// <param name="rsaId">The South African ID number of the community member.</param>
        /// <returns>
        /// A view displaying the community member's details and their associated opportunities.
        /// </returns>
        /// <remarks>
        /// This method attempts to retrieve the community member first by their unique identifier. 
        /// If not found and a valid RSA ID number is provided, it attempts to retrieve the member by RSA ID.
        /// It then gathers the member's assigned opportunities and returns a populated view model to the view.
        /// </remarks>
        /// <exception cref="ArgumentNullException">
        /// Thrown if the community member cannot be found by either ID or RSA ID.
        /// </exception>
        [HttpPost]
        public async Task<IActionResult> GetCommunityMember(Guid id, string rsaId)
        {
            CommunityMemberViewModel member = null;

            if (id != Guid.Empty)
            {
                member = await _context.GetCommunityMemberByIdAsync(id);
            }

            if (member == null && !string.IsNullOrWhiteSpace(rsaId))
            {
                member = await _context.GetCommunityMemberByIdNumberAsync(rsaId);
            }

            Guard.AgainstNull(member, nameof(member));

            var assignedOpportunities = await _communityMemberOpportunityService.GetOpportunityByCommunityMemberIdAsync(member.Id);
            var beneficiaries = await _beneficiaryService.GetBeneficiariesByMainMemberIdAsync(member.Id);

            var viewModel = new CommunityMemberDetailsViewModel
            {
                CommunityMember = member,
                AssignedOpportunities = assignedOpportunities,
                CommunityMemberId = member.Id,
                FullName = member.FullName,
                LastName = member.LastName,
                BeneficiaryCount = beneficiaries.Count(),
                Beneficiaries = beneficiaries
            };

            return View(viewModel);
        }

        /// <summary>
        /// Generates and returns a PDF residence confirmation letter for a specified community member.
        /// </summary>
        /// <param name="id">The unique identifier (GUID) of the community member.</param>
        /// <returns>
        /// A FileStreamResult containing the generated PDF document, or an error if validation fails.
        /// </returns>
        /// <exception cref="ArgumentException">Thrown when the provided <paramref name="id"/> is an empty GUID.</exception>
        /// <exception cref="ArgumentNullException">Thrown when the community member or village data is not found.</exception>
        public async Task<IActionResult> PrintMemberResidenceLetter(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));
            var member = await _context.GetCommunityMemberByIdAsync(id);
            Guard.AgainstNull(member, nameof(member));
            var village = await _villageService.GetVillageAsync(member.VillageId);
            Guard.AgainstNull(village, nameof(village));
            var ward = await _wardService.GetWardByIdAsync(member.WardId);

            CommunityMemberResidenceLetterViewModel letter = new()
            {
                AddressLine1 = member.StreetLine,
                AddressLine2 = string.IsNullOrEmpty(member.City) ? member.Suburb : member.City,
                Cellphone = member.PhoneNumber,
                IDNumber = member.IDNumber,
                Email = member.Email,
                FullName = $"{member.Title} {member.FullName} {member.LastName}",
                PostalCode = member.PostalCode,
                MunicipalityName = ward.Municipality.Name,
                VillageName = village.Name,
                Ward = ward.Description,
                MunicipalLogo = ward.Municipality.Logo,
                Mayor = ward.Municipality.Logo,
                //MunicipalityAddress1 = ward.Municipality.
            };

            var pdf = await _pdfService.RenderViewToPdfAsync(nameof(GetProofOfResidence), letter);
            return File(pdf, "application/pdf", $"{member.FullName}{member.LastName}ResidenceConfirmation.pdf");
        }

        #region Private

        /// <summary>
        /// Creates a <see cref="SelectList"/> from a collection of items using the specified value and text selectors.
        /// </summary>
        /// <typeparam name="T">The type of the items in the collection.</typeparam>
        /// <param name="items">The collection of items to convert into a select list.</param>
        /// <param name="valueSelector">A function to select the value for each item.</param>
        /// <param name="textSelector">A function to select the display text for each item.</param>
        /// <returns>A <see cref="SelectList"/> constructed from the specified items.</returns>
        private static SelectList CreateSelectList<T>(IEnumerable<T> items, Func<T, string> valueSelector, Func<T, string> textSelector)
        {
            var selectListItems = items.Select(item => new SelectListItem
            {
                Value = valueSelector(item),
                Text = textSelector(item)
            });

            return new SelectList(selectListItems, "Value", "Text");
        }

        /// <summary>
        /// Retrieves a village by its unique identifier.
        /// </summary>
        /// <param name="villageId">The unique identifier of the village.</param>
        /// <returns>A <see cref="VillageViewModel"/> representing the village.</returns>
        /// <exception cref="ArgumentException">Thrown if <paramref name="villageId"/> is an empty GUID.</exception>
        private async Task<VillageViewModel> GetVillage(Guid villageId)
        {
            Guard.AgainstEmptyGuid(villageId, nameof(villageId));

            var village =  await _villageService.GetVillageAsync(villageId);

            return village;
        }

        /// <summary>
        /// Retrieves a traditional council by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the traditional council.</param>
        /// <returns>A <see cref="TraditionalCouncilViewModel"/> representing the traditional council.</returns>
        /// <exception cref="ArgumentException">Thrown if <paramref name="id"/> is an empty GUID.</exception>
        private async Task<TraditionalCouncilViewModel> GetTraditionalCouncil(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            var traditionalCouncil = await _traditionalCouncilService.GetTraditionalCouncilAsync(id);

            return traditionalCouncil;
        }

        /// <summary>
        /// Retrieves a project by its unique identifier.
        /// </summary>
        /// <param name="projectId">The unique identifier of the project.</param>
        /// <returns>A <see cref="ProjectViewModel"/> representing the project.</returns>
        /// <exception cref="ArgumentException">Thrown if <paramref name="projectId"/> is an empty GUID.</exception>
        private async Task<ProjectViewModel> GetProject(Guid projectId)
        {
            Guard.AgainstEmptyGuid(projectId, nameof(projectId));

            var project = await _projectService.GetProjectByIdAsync(projectId);

            return project;
        }
        #endregion

    }
}
