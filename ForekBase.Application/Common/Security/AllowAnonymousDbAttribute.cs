// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the AllowAnonymousDbAttribute class

#region Usings
using System;
using Microsoft.AspNetCore.Authorization;
#endregion

namespace ForekBase.Application.Common.Security
{
    /// <summary>
    /// Marks a controller or action as publicly accessible.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Authorization in this application runs in two layers, and this single attribute
    /// opts an endpoint out of both:
    /// </para>
    /// <list type="number">
    /// <item>
    /// The framework layer — the global fallback policy requires an authenticated user.
    /// Because this attribute implements <see cref="IAllowAnonymous"/>, ASP.NET Core
    /// treats the endpoint as anonymous exactly as it would for
    /// <c>[AllowAnonymous]</c>.
    /// </item>
    /// <item>
    /// The permission layer — <c>DbAuthorizationMiddleware</c> checks the requested
    /// controller/action/verb against role grants in the database. It skips endpoints
    /// carrying this attribute.
    /// </item>
    /// </list>
    /// <para>
    /// Applying the two attributes separately is what previously locked the sign-in page
    /// out of the application: <c>[AllowAnonymous]</c> satisfied the framework but not the
    /// database layer. Prefer this attribute so the two layers cannot drift apart.
    /// </para>
    /// <para>
    /// It lives in the Application layer rather than the Web layer so that
    /// <c>ControllerActionDiscoveryHostedService</c> in the Infrastructure layer can
    /// detect it when it populates the permission table at startup.
    /// </para>
    /// </remarks>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class AllowAnonymousDbAttribute : Attribute, IAllowAnonymous
    {
    }
}
