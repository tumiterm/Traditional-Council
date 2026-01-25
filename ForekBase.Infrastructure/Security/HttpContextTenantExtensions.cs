using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Infrastructure.Security
{
    public static class HttpContextTenantExtensions
    {
        private const string TenantClaimType = "tenantId"; // Adjust if you use another claim name

        public static Guid? GetTenantId(this HttpContext ctx)
        {
            var idStr = ctx.User?.FindFirst(TenantClaimType)?.Value;
            if (Guid.TryParse(idStr, out var tid))
                return tid;
            return null;
        }
    }
}
