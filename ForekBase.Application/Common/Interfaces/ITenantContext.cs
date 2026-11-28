// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the ITenantContext interface

#region Usings
using System;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Supplies the tenant whose data the current operation may see.
    /// </summary>
    /// <remarks>
    /// This application is multi-tenant: several traditional councils share one database.
    /// Until now only <c>UserAccount</c> and <c>ProductKey</c> carried a tenant, and there
    /// were no query filters, so any authenticated user could read and write every other
    /// council's members, plots, levies, burials and disputes.
    /// </remarks>
    public interface ITenantContext
    {
        /// <summary>
        /// Gets the tenant for the current operation, or <see langword="null"/> when there is
        /// no tenant in scope (an unauthenticated request, or a startup task).
        /// </summary>
        Guid? CurrentTenantId { get; }

        /// <summary>
        /// Gets a value indicating whether tenant filtering is currently suppressed.
        /// </summary>
        bool IsFilterSuppressed { get; }

        /// <summary>
        /// Suppresses tenant filtering until the returned handle is disposed.
        /// </summary>
        /// <returns>A handle that restores filtering when disposed.</returns>
        /// <remarks>
        /// Needed by work that legitimately spans tenants and runs with no user: applying
        /// migrations, discovering controller actions, seeding, licence housekeeping, and
        /// platform administration of tenants themselves. Every call site should be
        /// deliberate and few — suppressing it in a request-handling path would reopen the
        /// cross-tenant leak this exists to close.
        /// </remarks>
        IDisposable SuppressFilter();
    }
}
