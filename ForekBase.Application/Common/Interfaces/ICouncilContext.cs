// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ICouncilContext interface

#region Usings
using System;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Supplies the traditional council whose records the current operation may see.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is the second of two scopes, and it is not the same as <see cref="ITenantContext"/>.
    /// A tenant is a licensing concept — a customer or an installation — and one tenant holds
    /// many traditional councils. Tenant isolation therefore stops a customer reading another
    /// customer's data and does nothing at all about a clerk of one council reading another
    /// council's inside the same tenant. Every screen took the council from the query string
    /// and trusted it, so that was a URL edit away.
    /// </para>
    /// <para>
    /// A <see langword="null"/> council is not "no access": it means the signed-in user is not
    /// confined to one council, which is what an administrator or a platform user is. Scoping
    /// is therefore opt-in per user account, and assigning a council to an account is the
    /// deliberate act that confines it.
    /// </para>
    /// </remarks>
    public interface ICouncilContext
    {
        /// <summary>
        /// Gets the council the current operation is confined to, or <see langword="null"/>
        /// when it is not confined to one (an administrator, or a startup task).
        /// </summary>
        Guid? CurrentCouncilId { get; }

        /// <summary>
        /// Gets a value indicating whether the current operation is confined to one council.
        /// </summary>
        bool IsCouncilScoped { get; }

        /// <summary>
        /// Gets a value indicating whether council filtering is currently suppressed.
        /// </summary>
        bool IsFilterSuppressed { get; }

        /// <summary>
        /// Suppresses council filtering until the returned handle is disposed.
        /// </summary>
        /// <returns>A handle that restores filtering when disposed.</returns>
        /// <remarks>
        /// For the same narrow set of callers as <see cref="ITenantContext.SuppressFilter"/>:
        /// migrations, seeding and startup discovery, which run with no user in scope. Using
        /// it inside a request would reopen the cross-council leak it exists to close.
        /// </remarks>
        IDisposable SuppressFilter();
    }
}
