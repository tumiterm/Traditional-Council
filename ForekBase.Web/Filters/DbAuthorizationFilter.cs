using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Authentication;
using ForekBase.Application.Service.Permissions;
using ForekBase.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace ForekBase.Web.Filters
{
    public class DbAuthorizationFilter
    {
        private readonly IUnitOfWork _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly IPermissionCache _cache;
        private readonly IUserAccountService _userService;

        public DbAuthorizationFilter(IUnitOfWork context, IHttpContextAccessor httpContextAccessor, IUserAccountService userService, IPermissionCache cache)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _userService = userService;
            _cache = cache;
        }

        //public void OnAuthorization(AuthorizationFilterContext context)
        //{
        //    var user = _httpContextAccessor.HttpContext.User.Identity?.Name;
        //    if (string.IsNullOrEmpty(user))
        //    {
        //        context.Result = new UnauthorizedResult();
        //        return;
        //    }

        //    var routeData = context.RouteData;
        //    var controller = routeData.Values["controller"]?.ToString();
        //    var action = routeData.Values["action"]?.ToString();

        //    var userRoles = _context.UserAccount.
        //        .Where(u => u.Username == user)
        //        .SelectMany(u => u.UserRoles.Select(ur => ur.Role))
        //        .ToList();

        //    var userRoless = _userService.

        //    bool allowed = _context.Role
        //        .Any(rp => userRoles.Contains(rp.Role) &&
        //                   rp.ControllerAction.ControllerName == controller &&
        //                   rp.ControllerAction.ActionName == action);

        //    if (!allowed)
        //    {
        //        context.Result = new ForbidResult();
        //    }
        //}
    }
}
