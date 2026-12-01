// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/04/2025 18:30 PM
// Purpose:         Defines the CommunityMemberController Class

#region Usings
using AutoMapper.Execution;
using ForekBase.Application.Common.Utility;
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
using System.Collections.Generic;
using System.Linq;
using System.Threading;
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

        /// <summary>Default page size for the members list.</summary>
        private const int DefaultPageSize = 25;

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
            await PopulateRegistrationDropdownsAsync();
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
            // Server-side validation restored. This block was commented out, so the
            // view model data annotations were never enforced and malformed records
            // went straight to the service.
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                _logger.LogWarning("Validation failed registering a community member: {Errors}", string.Join(" | ", errors));
                TempData["error"] = "Please correct the highlighted fields and try again.";
                await PopulateRegistrationDropdownsAsync();
                return View(model);
            }


            try
            {
                var response = await _context.AddCommunityMemberAsync(model);

                if (response.IsError)
                {
                    TempData["error"] = response.ErrorDescription ?? response.Message;
                    ModelState.AddModelError(string.Empty, response.ErrorDescription ?? "An error occurred while registering the community member.");
                    // Without this the dropdowns come back empty on a failed submit.
                    await PopulateRegistrationDropdownsAsync();
                    return View(model);
                }

                TempData["success"] = "Member registered successfully!";
                return RedirectToAction(nameof(GetCommunityMembers));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while registering the community member.");
                TempData["error"] = "An unexpected error occurred. Please try again later.";
                await PopulateRegistrationDropdownsAsync();
                return View(model);
            }
        }

        /// <summary>
        /// Retrieves and displays a list of all registered community members.
        /// </summary>
        /// <returns>A view containing the list of community members.</returns>
        public async Task<IActionResult> GetCommunityMembers(
            int page = 1,
            int pageSize = DefaultPageSize,
            string search = null,
            CancellationToken cancellationToken = default)
        {
            // Paged at the database. This previously called GetAllCommunityMembersAsync,
            // loading every living member with five eager includes on every request.
            var members = await _context.GetCommunityMembersPagedAsync(page, pageSize, search, cancellationToken);

            ViewData["Search"] = search;

            return View(members);
        }
        /// <summary>
        /// Downloads the burial certificate for a given community member ID.
        /// </summary>
        /// <param name="id">The unique identifier of the community member.</param>
        /// <returns>
        /// The certificate as a PDF, or a redirect back to the member with the reason it could
        /// not be produced.
        /// </returns>
        /// <remarks>
        /// <para>
        /// This was a chain of seven guards, each of which threw an unhandled exception. Any
        /// missing piece - no death report, no funeral parlour on file, a village with no
        /// council - produced a 500 error page rather than a message, and the clerk had no way
        /// to tell which piece was missing.
        /// </para>
        /// <para>
        /// A burial that is not in a cemetery had no certificate at all: the guard on the plot
        /// identifier threw for every home or farm burial, which is exactly the case
        /// <c>BurialRecord.BurialSiteId</c> is nullable for. The plot and cemetery lines are now
        /// omitted from the certificate instead, and the burial preference is shown in their
        /// place.
        /// </para>
        /// </remarks>
        [HttpGet]
        public async Task<IActionResult> DownloadBurialCertificate(Guid id)
        {
            if (id == Guid.Empty)
            {
                TempData["error"] = "A community member is required.";
                return RedirectToAction(nameof(GetCommunityMembers));
            }

            try
            {
                var deathReport = await _deathReportService.GetDeathReportByCommunityMemberIdAsync(id);

                if (deathReport == null)
                {
                    TempData["error"] = "There is no death report for this member, so no certificate can be issued.";
                    return RedirectToAction(nameof(GetCommunityMember), new { id });
                }

                if (deathReport.CommunityMember == null)
                {
                    _logger.LogError(
                        "Death report {DeathReportId} came back without its community member.",
                        deathReport.Id);

                    TempData["error"] = "The deceased could not be read. Please contact support.";
                    return RedirectToAction(nameof(GetCommunityMember), new { id });
                }

                var member = deathReport.CommunityMember;

                // The plot is optional: a home or private-farm burial has none.
                BurialSiteViewModel burialSite = null;

                if (deathReport.BurialSiteId.HasValue && deathReport.BurialSiteId.Value != Guid.Empty)
                {
                    burialSite = await _burialSiteService.GetBurialSiteByIdAsync(deathReport.BurialSiteId.Value);

                    if (burialSite == null)
                    {
                        _logger.LogWarning(
                            "Death report {DeathReportId} points at burial plot {BurialSiteId}, which was not found.",
                            deathReport.Id,
                            deathReport.BurialSiteId);
                    }
                }

                var traditionalCouncil = await _traditionalCouncilService
                    .GetTraditionalCouncilByVillageIdAsync(member.VillageId);

                var village = traditionalCouncil?.Villages?
                    .FirstOrDefault(v => v.Id == member.VillageId);

                // The funeral parlour is optional too: a family may make its own arrangements.
                string funeralServiceProvider = null;

                if (deathReport.ServiceProvidersId.HasValue
                    && deathReport.ServiceProvidersId.Value != Guid.Empty)
                {
                    var parlour = await _serviceProviderService
                        .GetServiceProviderByIdAsync(deathReport.ServiceProvidersId.Value);

                    funeralServiceProvider = parlour?.Name;
                }

                var certificate = new BurialCertificateViewModel
                {
                    DateOfDeath = deathReport.DateOfDeath,
                    DeceasedName = PersonValidation.ToDisplayName(member),
                    BurialDate = deathReport.BurialDate,
                    IDNumber = member.IDNumber,
                    BurialType = deathReport.BurialType.ToString(),
                    BurialPreference = deathReport.BurialPreference.ToString(),
                    CemeteryName = burialSite?.CemeteryName,
                    PlotNumber = burialSite?.PlotNumber,
                    FuneralServiceProvider = funeralServiceProvider,
                    TribalAuthority = traditionalCouncil?.Name,
                    VillageName = village?.Name ?? deathReport.VillageName,
                    TribalLogo = traditionalCouncil?.Logo,
                };

                var pdf = await _pdfService.RenderViewToPdfAsync(nameof(GetBurialCertificate), certificate);

                // The deceased name goes in the download name, so it is stripped of anything
                // that is not safe in a file name or a Content-Disposition header.
                var fileName = $"{SanitiseFileName(certificate.DeceasedName)}-BurialCertificate.pdf";

                return File(pdf, "application/pdf", fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to produce the burial certificate for member {MemberId}.", id);

                TempData["error"] = "The burial certificate could not be produced. Please try again.";
                return RedirectToAction(nameof(GetCommunityMember), new { id });
            }
        }

        /// <summary>
        /// Strips a name down to what is safe in a file name.
        /// </summary>
        /// <param name="value">The name to clean.</param>
        /// <returns>The cleaned name, or "Certificate" when nothing usable is left.</returns>
        private static string SanitiseFileName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "Certificate";
            }

            var invalid = System.IO.Path.GetInvalidFileNameChars();

            var cleaned = new string(value
                .Where(c => !invalid.Contains(c) && c != '"' && c != ',' && c != ';' && !char.IsControl(c))
                .ToArray())
                .Trim();

            return string.IsNullOrWhiteSpace(cleaned) ? "Certificate" : cleaned;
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
            // This returned a hardcoded dummy letter — a fabricated name, a plausible
            // South African ID number and an invented chief. It is the Razor template
            // used by DownloadEmploymentConfirmationPdf, so it is served empty; a real
            // letter is produced from member data by that action.
            return View(new EmploymentConfirmationViewModel());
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

            // The emptiness check has to come first. It used to run *after*
            // assignedOpps.OrderByDescending(...), so a member with no opportunities threw
            // a NullReferenceException before the friendly BadRequest could be returned.
            if (assignedOpps == null || assignedOpps.Count == 0)
            {
                _logger.LogWarning("No assigned opportunities for member {MemberId}.", id);
                TempData["error"] = "This member has no assigned opportunities, so no letter can be produced.";
                return RedirectToAction(nameof(GetCommunityMember), new { id });
            }

            var primaryOpp = assignedOpps
                .Where(o => o.Opportunity != null)
                .OrderByDescending(o => o.Opportunity.StartDate)
                .FirstOrDefault();

            if (primaryOpp?.Opportunity == null)
            {
                _logger.LogWarning("Member {MemberId} has opportunity links with no opportunity attached.", id);
                TempData["error"] = "This member's opportunity records are incomplete, so no letter can be produced.";
                return RedirectToAction(nameof(GetCommunityMember), new { id });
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
                SignedBy = $"{traditionalCouncil.Chief.Title} {traditionalCouncil.Chief.FullName} {traditionalCouncil.Chief.LastName}",
                PositionTitle = "Traditional Leader",
                TraditionalCouncil = village.TraditionalCouncil.Name.Replace("Traditional Council",""),
                // A village may have several headmen now, so this joins them. It also used to
                // dereference village.Headsmen unguarded on a nullable foreign key, so a
                // village with no headman threw while producing an employment letter.
                Headsmen = village.HeadmanNames.Count == 0
                    ? "the Traditional Council"
                    : string.Join(", ", village.HeadmanNames),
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
        // Reachable by GET and POST. It was [HttpPost] only, while the members list links
        // to it with <a asp-route-id="..."> — a GET — so opening a member from the list
        // could only ever produce 405 Method Not Allowed. The search form still posts.
        [HttpGet]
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

            // Not finding a member is an ordinary search outcome, not a fault. This used
            // to trip a guard clause and surface as a 500.
            if (member == null)
            {
                _logger.LogInformation(
                    "Community member lookup found nothing. Id: {Id}, ID number supplied: {HasRsaId}.",
                    id, !string.IsNullOrWhiteSpace(rsaId));
                TempData["error"] = "No community member was found for those details.";
                return RedirectToAction(nameof(SearchCommunityMember));
            }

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
                // ward and ward.Municipality may both be missing; this used to dereference
                // them unguarded.
                MunicipalityName = ward?.Municipality?.Name,
                VillageName = village.Name,
                Ward = ward?.Description,
                MunicipalLogo = ward?.Municipality?.Logo,
                // Was assigned ward.Municipality.Logo, so the mayor's name rendered as an
                // image path. Municipality.Mayor is the correct source.
                Mayor = ward?.Municipality?.Mayor,
                //MunicipalityAddress1 = ward.Municipality.
            };

            var pdf = await _pdfService.RenderViewToPdfAsync(nameof(GetProofOfResidence), letter);
            return File(pdf, "application/pdf", $"{member.FullName}{member.LastName}ResidenceConfirmation.pdf");
        }

        #region Private

        /// <summary>
        /// Populates the ward and village dropdowns used by the registration form.
        /// </summary>
        /// <remarks>
        /// Shared by the GET and by every failure path of the POST. Previously only the GET
        /// filled them, so a rejected submission redisplayed the form with empty dropdowns.
        /// Reference data is treated as optional: a ward with no municipality or a village
        /// with no headsman used to throw a NullReferenceException here.
        /// </remarks>
        private async Task PopulateRegistrationDropdownsAsync()
        {
            var wards = (await _wardService.GetAllWardsAsync())?.ToList() ?? new List<WardViewModel>();
            var villages = (await _villageService.GetAllVillagesAsync())?.ToList() ?? new List<VillageViewModel>();

            if (wards.Count == 0 || villages.Count == 0)
            {
                _logger.LogWarning(
                    "Registration form opened with incomplete reference data. Wards: {WardCount}, villages: {VillageCount}.",
                    wards.Count, villages.Count);
                TempData["error"] = "Wards and villages must be captured before community members can be registered.";
            }

            ViewBag.WardId = CreateSelectList(wards,
                w => w.Id.ToString(),
                // Reads MunicipalityName: the ward view model no longer carries the
                // municipality entity, and this guard would have silently dropped the
                // municipality from every label once it stopped being loaded.
                w => $"Ward {w.Number}{(string.IsNullOrWhiteSpace(w.Description) ? string.Empty : $" - {w.Description}")}"
                     + (string.IsNullOrWhiteSpace(w.MunicipalityName) ? string.Empty : $" <<{w.MunicipalityName}>>"));

            // Previously rendered the surname twice ("Headsmen: Dlamini Dlamini").
            ViewBag.VillageId = CreateSelectList(villages,
                v => v.Id.ToString(),
                v => v.HeadmanNames.Count == 0
                    ? $"{v.Code} - {v.Name}"
                    : $"{v.Code} - {v.Name} | Headmen: {string.Join(", ", v.HeadmanNames)}");
        }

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
