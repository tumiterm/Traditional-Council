// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilClaimValidator class

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Infrastructure.Repository;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Web.Middleware
{
    /// <summary>
    /// Checks, on every request, that the council in the signed-in user's cookie still matches
    /// the council recorded on their account — and rejects the cookie when it does not.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Why this exists.</b> The <c>councilId</c> claim is minted at sign-in and then lives in
    /// the cookie, so an account's confinement took effect only at the user's next sign-in. For
    /// <i>granting</i> a council that is merely untidy. For <i>revoking</i> or <i>changing</i>
    /// one it is wrong: an administrator who has just confined somebody to one council would be
    /// told it was done while that person's open session carried on seeing every council, for up
    /// to the eight hours the cookie lives. An administrative action that appears to take effect
    /// and does not is worse than one that is plainly deferred.
    /// </para>
    /// <para>
    /// <b>Rejecting rather than rewriting.</b> The cookie could be re-issued with the new claim,
    /// which would be smoother. It is deliberately not: re-issuing silently changes what a
    /// signed-in person can see in the middle of their session, with the screen in front of them
    /// still showing records they can no longer open. Signing them out is the honest outcome —
    /// their access changed, so their session ends and they sign in to the access they now have.
    /// </para>
    /// <para>
    /// <b>The cost, stated.</b> One primary-key read per authenticated request. It is a single
    /// indexed lookup returning one nullable Guid, and it replaces a security property that
    /// otherwise could not be relied on at all. If it ever shows up in a profile, the answer is
    /// to cache it against the cookie's issue time, not to remove it.
    /// </para>
    /// <para>
    /// <b>Tenant filtering has to be suppressed for this read.</b> It runs inside the cookie
    /// handler, before the principal has been assigned to <c>HttpContext.User</c>, so
    /// <c>TenantContext</c> cannot see a tenant claim yet and the account would be filtered out
    /// of its own validation — every user would be signed out on their next request. Sign-in
    /// suppresses the filter for exactly the same reason.
    /// </para>
    /// </remarks>
    public static class CouncilClaimValidator
    {
        /// <summary>Claim carrying the council, as written by AuthController at sign-in.</summary>
        private const string CouncilClaimType = "councilId";

        /// <summary>
        /// Validates the council claim against the account, rejecting the principal on a
        /// mismatch.
        /// </summary>
        /// <param name="context">The cookie validation context.</param>
        public static async Task ValidateAsync(CookieValidatePrincipalContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            var principal = context.Principal;

            if (principal?.Identity?.IsAuthenticated != true)
            {
                return;
            }

            var userIdValue = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(userIdValue, out var userId) || userId == Guid.Empty)
            {
                // Nothing to check against. Left alone rather than rejected: a cookie with no
                // user identifier is a problem for the authorisation layer, not this one.
                return;
            }

            var services = context.HttpContext.RequestServices;
            var unitOfWork = services.GetService(typeof(IUnitOfWork)) as IUnitOfWork;
            var tenantContext = services.GetService(typeof(ITenantContext)) as ITenantContext;

            if (unitOfWork == null)
            {
                return;
            }

            Guid? recorded;

            var suppression = tenantContext?.SuppressFilter();

            try
            {
                var account = await unitOfWork.UserAccount.GetEntityAsync<UserAccount>(
                    u => u.Id == userId,
                    cancellationToken: context.HttpContext.RequestAborted);

                if (account == null)
                {
                    // The account is gone. Whatever the cookie says, it no longer stands for
                    // anybody.
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(
                        CookieAuthenticationDefaults.AuthenticationScheme);

                    return;
                }

                recorded = account.TraditionalCouncilId;
            }
            finally
            {
                suppression?.Dispose();
            }

            var claimed = principal.FindFirst(CouncilClaimType)?.Value;

            var claimedCouncil = Guid.TryParse(claimed, out var parsed) && parsed != Guid.Empty
                ? parsed
                : (Guid?)null;

            if (claimedCouncil == recorded)
            {
                return;
            }

            context.RejectPrincipal();

            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
