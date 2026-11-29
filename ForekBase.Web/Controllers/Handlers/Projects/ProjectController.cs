// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    04/Jun/2025 00:33 PM
// Purpose:         Defines the ProjectController.

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service;
using ForekBase.Application.Service.Community;
using ForekBase.Application.Service.Opportunitys;
using ForekBase.Application.Service.Projects;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Projects;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Projects
{
    /// <summary>
    /// Controller responsible for managing project-related operations such as creating,
    /// updating, retrieving, and viewing project information.
    /// </summary>
    public class ProjectController : Controller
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
        private readonly ILogger<ProjectController> _logger;

        /// <summary>
        /// Service for performing project-related business logic.
        /// </summary>
        private readonly IProjectService _projectService;

        /// <summary>
        /// Service for performing opportunity-related business logic.
        /// </summary>
        private readonly IOpportunityService _opportunityService;

        /// <summary>
        /// Service for performing village-related business logic.
        /// </summary>
        private readonly IVillageService _villageService;

        /// <summary>
        /// Service for performing service provider-related business logic.
        /// </summary>
        private readonly IServiceProviderService _serviceProviderService;

        /// <summary>
        /// Service for performing project-subcontracting business logic.
        /// </summary>
        private readonly IProjectSubcontractorService _projectSubcontractorService;

        /// <summary>
        /// Service for performing communityMembers business logic.
        /// </summary>
        private readonly ICommunityMembersService _communityMembersService;

        /// <summary>
        /// Service for performing communityMembers-Opportunity business logic.
        /// </summary>
        private readonly ICommunityMemberOpportunityService _communityMemberOpportunityService;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="ProjectController"/> class.
        /// </summary>
        /// <param name="unitOfWork">The unit of work instance.</param>
        /// <param name="contextAccessor">Provides access to the HTTP context.</param>
        /// <param name="logger">Logger instance for logging information.</param>
        /// <param name="projectService">Project service instance for business logic.</param>
        /// <param name="hostEnvironment">The web host environment for accessing server paths and files.</param>
        public ProjectController(IUnitOfWork unitOfWork, IHttpContextAccessor contextAccessor, ILogger<ProjectController> logger, IProjectService projectService, IVillageService villageService, IOpportunityService opportunityService, IServiceProviderService serviceProviderService, IProjectSubcontractorService projectSubcontractorService, ICommunityMembersService communityMembersService, ICommunityMemberOpportunityService communityMemberOpportunityService)
        {
            _unitOfWork = unitOfWork;
            _contextAccessor = contextAccessor;
            _logger = logger;
            _projectService = projectService;
            _villageService = villageService;
            _opportunityService = opportunityService;
            _serviceProviderService = serviceProviderService;
            _projectSubcontractorService = projectSubcontractorService;
            _communityMembersService = communityMembersService;
            _communityMemberOpportunityService = communityMemberOpportunityService;
        }

        /// <summary>
        /// Handles the HTTP GET request to render the Add Project view.
        /// Retrieves and filters a list of villages to populate the selection dropdown in the view.
        /// </summary>
        /// <returns>Returns the Add Project view with a populated village dropdown list.</returns>
        [HttpGet]
        public async Task<IActionResult> AddProject() 
        {
            try
            {
                var villages = await _villageService.GetAllVillagesAsync();

                if(villages == null)
                {
                    throw new ArgumentNullException(nameof(villages));
                }

                var filterVillages = villages.Select(v => new SelectListItem()
                {
                    // v.Headsmen was dereferenced unguarded on a nullable foreign key, so a
                    // village with no headman threw here. A village may also have several now.
                    Text = $"({v.Code}){v.Name} | {v.TraditionalCouncil?.Name} | Headmen: {(v.HeadmanNames.Count == 0 ? "none assigned" : string.Join(", ", v.HeadmanNames))}",
                    Value = v.Id.ToString(),
                });

                ViewBag.VillageId = new SelectList(filterVillages, "Value", "Text");

            }catch (Exception)
            {
                throw;
            }
            return View();
        }

        /// <summary>
        /// Handles the HTTP GET request to display the Project Initiation view.
        /// </summary>
        /// <returns>Returns the Project Initiation view.</returns>
        [HttpGet]
        public IActionResult ProjectInitiation() => View();

        /// <summary>
        /// Handles the HTTP POST request to add a new project.
        /// Validates the project data and redirects based on subcontracting status.
        /// </summary>
        /// <param name="projectViewModel">The view model containing project details.</param>
        /// <returns>Redirects to the appropriate action based on the project type, or redisplays the form with errors.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProject(ProjectViewModel projectViewModel)
        {
            if(projectViewModel == null) 
            {
                throw new ArgumentNullException(nameof(projectViewModel));
            }

            var validationResponse = await _projectService.AddProjectAsync(projectViewModel);

            if(validationResponse.IsError)
            {
                TempData["error"] = validationResponse.Message;
                ModelState.AddModelError(string.Empty, validationResponse.ErrorDescription ?? "An error occurred while creating the project.");
                return View(projectViewModel);
            }

            if (projectViewModel.IsSubContracting)
            {
                TempData["success"] = "Project created successfully! Please proceed to add subcontracting information";
                return RedirectToAction(nameof(AddProjectSubcontractor));
            }

            return RedirectToAction(nameof(AddProjectOpportunity));
        }

        /// <summary>
        /// Handles the HTTP GET request to render the Add Project Opportunity view.
        /// Retrieves and filters a list of projects for selection in the view.
        /// </summary>
        /// <returns>Returns the Add Project Opportunity view with a project selection dropdown.</returns>
        [HttpGet]
        public async Task<IActionResult> AddProjectOpportunity()
        {
            try
            {
                var projects = await _projectService.GetAllProjectsAsync();

                if (projects == null)
                {
                    throw new ArgumentNullException(nameof(projects));
                }

                var filterProjects = projects.Select(p => new SelectListItem()
                {
                    Text = $"{p.Name} | {p.ImplementingAgency}",
                    Value = p.Id.ToString(),
                });

                ViewBag.ProjectId = new SelectList(filterProjects, "Value", "Text");

            }
            catch (Exception)
            {
                throw;
            }
            return View();
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new project opportunity.
        /// Validates and submits the opportunity data.
        /// </summary>
        /// <param name="opportunityViewModel">The view model containing opportunity details.</param>
        /// <returns>Redirects to the opportunity list on success or redisplays the form with errors.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProjectOpportunity(OpportunityViewModel opportunityViewModel)
        {
            if (opportunityViewModel == null)
            {
                throw new ArgumentNullException(nameof(opportunityViewModel));
            }

            var validationResponse = await _opportunityService.AddOpportunityAsync(opportunityViewModel);

            if (validationResponse.IsError)
            {
                TempData["error"] = validationResponse.Message;
                ModelState.AddModelError(string.Empty, validationResponse.ErrorDescription ?? "An error occurred while adding the opportunity...");
                return View(opportunityViewModel);
            }

            TempData["success"] = "Opportunity added successfully!";
            return RedirectToAction(nameof(GetOpportunities));
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve and display all project opportunities.
        /// </summary>
        /// <returns>Returns the view with a list of available opportunities.</returns>
        [HttpGet]
        public async Task<IActionResult> GetOpportunities()
        {
            var opportunities = await _opportunityService.GetAllOpportunitysAsync();

            if (!opportunities.Any())
            {
                TempData["error"] = "No opportunities found yet...";
                return View(opportunities);
            }

            return View(opportunities);
        }

        /// <summary>
        /// Handles the HTTP GET request to display the form for adding a new project sub-contractor.
        /// </summary>
        /// <returns>A view with a form to add a new project sub-contractor.</returns>
        public async Task<IActionResult> AddProjectSubcontractor()
        {
            try
            {
                var projects = await _projectService.GetAllProjectsAsync();
                var serviceProviders = await _serviceProviderService.GetAllServiceProvidersAsync();

                if (projects == null || !projects.Any())
                {
                    ModelState.AddModelError("", "No projects available.");
                }

                if (serviceProviders == null || !serviceProviders.Any())
                {
                    ModelState.AddModelError("", "No service providers available.");
                }

                var filterProjects = projects?.Select(p => new SelectListItem()
                {
                    Text = $"{p.Name} | <<{p.Status}>>",
                    Value = p.Id.ToString(),
                }) ?? Enumerable.Empty<SelectListItem>();

                var filterServiceProviders = serviceProviders?.Select(sp => new SelectListItem()
                {
                    Text = $"{sp.Name} | <<{sp.BusinessType}>>",
                    Value = sp.Id.ToString(),
                }) ?? Enumerable.Empty<SelectListItem>();

                ViewBag.ProjectId = new SelectList(filterProjects, "Value", "Text");
                ViewBag.ServiceProviderId = new SelectList(filterServiceProviders, "Value", "Text");
            }
            catch (Exception)
            {
                throw;
            }
            return View();
        }

        /// <summary>
        /// Handles the HTTP POST request to add a new project sub-contractor.
        /// </summary>
        /// <param name="projectSubcontractorViewModel">The view model containing the project sub-contractor details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddProjectSubcontractor(ProjectSubcontractorViewModel projectSubcontractorViewModel)
        {
            try
            {
                var response = await _projectSubcontractorService.AddProjectSubcontractorAsync(projectSubcontractorViewModel);
                if (response.IsError)
                {
                    _logger.LogError("Failed to add project sub-contractor: {ErrorMessage}", response.Message);
                    TempData["error"] = "Error: Registration failed.";
                    return View(projectSubcontractorViewModel);
                }

                TempData["success"] = "Project sub-contractor Successfully Registered.";
                return RedirectToAction(nameof(GetProjectSubcontractors));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while adding a project sub-contractor.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return View(projectSubcontractorViewModel);
            }
        }

        /// <summary>
        /// Retrieves and displays all project subcontractors.
        /// </summary>
        /// <returns>Returns the view with a list of project subcontractors.</returns>
        public async Task<IActionResult> GetProjectSubcontractors()
        {
            var itemList = await _projectSubcontractorService.GetAllProjectSubcontractorAsync();

            if (!itemList.Any())
            {
                TempData["error"] = "No project subcontractor(s) found...";
                return View(itemList);
            }

            return View(itemList);
        }

        /// <summary>
        /// Handles the HTTP GET request to retrieve a specific project sub-contractor by ID.
        /// </summary>
        /// <param name="id">The unique identifier of the sub-contractor.</param>
        /// <returns>A view with the sub-contractor details, or NotFound if the sub-contractor does not exist.</returns>
        [HttpGet]
        public async Task<IActionResult> GetProjectSubcontractorDetails(Guid id)
        {
            try
            {
                var projectSubcontractor = await _projectSubcontractorService.GetProjectSubcontractorByIdAsync(id);
                var projects = await _projectService.GetAllProjectsAsync();
                var projectSubcontractors = await _projectSubcontractorService.GetAllProjectSubcontractorAsync(); 

                if (projectSubcontractor == null)
                {
                    _logger.LogWarning("project sub-contractor with ID {Id} not found.", id);
                    return NotFound();
                }

                ViewBag.ProjectId = CreateSelectList(projects,
                p => p.Id.ToString(),
                p => $"{p.Name} | ({p.StartDate.ToShortDateString()} - {p.EndDate.ToShortDateString()})");

                ViewBag.ProjectSubcontractorId = CreateSelectList(projectSubcontractors,
                psc => psc.Id.ToString(),
                psc => $"({psc.ServiceProvider.RegistrationNumber}) {psc.ServiceProvider.Name} | {psc.ServiceProvider.BusinessType}");

                return View(projectSubcontractor);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve project sub-contractor with ID {Id}.", id);
                TempData["error"] = "An unexpected error occurred while retrieving the project sub-contractor.";
                return RedirectToAction(nameof(GetProjectSubcontractors));
            }
        }

        /// <summary>
        /// Handles the HTTP GET request to display the form for assigning a community member to an opportunity.
        /// Populates dropdowns with available community members and opportunities.
        /// </summary>
        /// <returns>Returns the view with the assignment form and preloaded data.</returns>
        [HttpGet]
        public async Task<IActionResult> AssignMemberOpportunity()
        {
            AddListCommunityMemberOpportunityViewModel model = new();
            var commOppMembers = await _communityMemberOpportunityService.GetAllCommunityMembersOpportunitysAsync();
            model.ListCommMembersOpportunity = commOppMembers.ToList();

            try
            {
                var communityMembers = await _communityMembersService.GetAllCommunityMembersAsync();
                var opportunities = await _opportunityService.GetAllOpportunitysAsync();

                if(communityMembers == null || opportunities == null)
                {
                    _logger.LogWarning("Error: something went wrong...");
                    throw new Exception("Error: something went wrong...");
                }

                ViewBag.CommunityMemberId = CreateSelectList(communityMembers,
                cm => cm.Id.ToString(),
                cm => $"{cm.Title} - {cm.FullName} {cm.LastName} <<{cm.Village.Name} ({cm.Ward.Description})>>");

                ViewBag.OpportunityId = CreateSelectList(opportunities,
                o => o.Id.ToString(),
                o => $"{o.Name} ({o.Type})");
            }
            catch (Exception)
            {
                throw;
            }
            return View(model);  
        }

        /// <summary>
        /// Handles the HTTP POST request to assign a community member a job opportunity.
        /// </summary>
        /// <param name="model">The view model containing the assignment details.</param>
        /// <returns>A redirect to the list view on success, or the same view with errors on failure.</returns>
        [HttpPost]
        public async Task<IActionResult> AssignMemberOpportunity(AddListCommunityMemberOpportunityViewModel model)
        {
            try
            {
                var response = await _communityMemberOpportunityService.AddCommunityMemberOpportunityAsync(model.CommunityMemberOpportunity);
                if (response.IsError)
                {
                    _logger.LogError("Failed to to make the necessary assigment: {ErrorMessage}", response.Message);
                    TempData["error"] = "Error: Assignment failed.";
                    return View(model);
                }

                TempData["success"] = "Community member successfully assigned opportunity.";
                return RedirectToAction(nameof(AssignMemberOpportunity));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred while assigning member opportunity.");
                TempData["error"] = "An unexpected error occurred. Please try again.";
                return View(model);
            }
        }

        /// <summary>
        /// Generates a SelectList for dropdowns using a collection of items and selector functions.
        /// </summary>
        /// <typeparam name="T">The type of the items in the list.</typeparam>
        /// <param name="items">The source collection of items.</param>
        /// <param name="valueSelector">Function to extract the value field.</param>
        /// <param name="textSelector">Function to extract the display text.</param>
        /// <returns>A SelectList to be used in a dropdown.</returns>
        private static SelectList CreateSelectList<T>(IEnumerable<T> items, Func<T, string> valueSelector, Func<T, string> textSelector)
        {
            var selectListItems = items.Select(item => new SelectListItem
            {
                Value = valueSelector(item),
                Text = textSelector(item)
            });

            return new SelectList(selectListItems, "Value", "Text");
        }
    }
}
