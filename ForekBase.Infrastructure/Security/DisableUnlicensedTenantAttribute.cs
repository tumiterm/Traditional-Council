using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Domain.Constants;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Infrastructure.Security
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class DisableUnlicensedTenantAttribute : Attribute, IAsyncAuthorizationFilter
    {
        public bool AllowLicensedButNonDefault { get; set; } = true;

        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            var httpContext = context.HttpContext;
            var tenantId = httpContext.GetTenantId();

            // If unauthenticated, let existing auth handle it
            if (tenantId == null)
                return;

            // If default unlicensed tenant => block immediately
            if (tenantId.Value == LicensingConstants.DefaultUnlicensedTenantId)
            {
                context.Result = new ForbidResult();
                return;
            }
            if (AllowLicensedButNonDefault)
            {
                // Validate active license (optional – you can skip if only default matters)
                var licenseSvc = httpContext.RequestServices.GetRequiredService<IProductKeyService>();
                var hasValid = await licenseSvc.HasValidActiveAsync(tenantId.Value);
                if (!hasValid)
                {
                    context.Result = new ForbidResult();
                }
            }
        }
    }
}
