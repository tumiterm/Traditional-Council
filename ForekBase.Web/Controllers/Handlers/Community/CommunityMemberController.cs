// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    21/04/2025 18:30 PM
// Purpose:         Defines the CommunityMemberController Class

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Community;
using Microsoft.AspNetCore.Mvc;
#endregion

namespace ForekBase.Web.Controllers.Handlers.Community
{
    public class CommunityMemberController : Controller
    {
        #region Private Fields
        private readonly ICommunityMembersService _context;
        private readonly IHttpContextAccessor _contextAccessor;
        private readonly ILogger<CommunityMemberController> _logger;
        #endregion

        public CommunityMemberController(ICommunityMembersService context, IHttpContextAccessor contextAccessor, ILogger<CommunityMemberController> logger)
        {
            _context = context;
            _contextAccessor = contextAccessor;
            _logger = logger;
        }
        public IActionResult Index()
        {
            return View();
        }
    }
}
