// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    25/05/2025 17:20 PM
// Purpose:         Defines the CouncilMembersController

#region Usings
using ForekBase.Application.Common.Utility;
using ForekBase.Application.Service;
using ForekBase.Application.Service.CouncilMembers;
using ForekBase.Application.Service.Fam;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Family;
using ForekBase.Web.Controllers.Handlers.FamilyHandler;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
#endregion

namespace ForekBase.Web.Controllers.Handlers.CouncilMembers
{
    /// <summary>
    /// Controller responsible for handling CouncilMembers-related operations,
    /// </summary>
    public class CouncilMembersController : Controller
    {
        #region Private Fields
        private readonly ITraditionalCouncilMembersService _councilMembersService;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<CouncilMembersController> _logger;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="CouncilMembersController"/> class.
        /// </summary>
        /// <param name="councilMembersService">Service for managing councilMembers-related operations.</param>
        /// <param name="contextAccessor">Provides access to the current HTTP context.</param>
        /// <param name="logger">Logger instance for logging family controller events.</param>
        public CouncilMembersController(ITraditionalCouncilMembersService councilMembersService, IHttpContextAccessor contextAccessor, ILogger<CouncilMembersController> logger)
        {
            _councilMembersService = councilMembersService;
            _contextAccessor = contextAccessor;
            _logger = logger;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RegisterTraditionalCouncilMember(TraditionalCouncilMemberViewModel model)
        {
            var validationResponse = await _councilMembersService.CreateTraditionalCouncilMemberAsync(model);

            if (validationResponse.IsError)
            {
                throw new InvalidOperationException(ValidationHelper.DisplayValidationResponse(validationResponse));
            }

            TempData["success"] = "Member registered successfully";
   
            return RedirectToAction("GetTraditionalOffices", "TraditionalCouncilOffice");
        }
    }
}
