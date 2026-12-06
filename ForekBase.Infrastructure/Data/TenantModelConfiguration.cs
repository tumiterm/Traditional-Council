// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the TenantModelConfiguration class

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Domain.Entities.Permissions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
#endregion

namespace ForekBase.Infrastructure.Data
{
    /// <summary>
    /// Applies tenant ownership across the model: a shadow <c>TenantId</c> column, an index
    /// on it, and a global query filter, on every entity that is not explicitly exempt.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>The exemption list is a deny-list on purpose.</b> Anything not named below is
    /// tenant-scoped, so a newly added entity is isolated by default and someone has to make
    /// a deliberate, reviewable decision to share it. The opposite arrangement — opting each
    /// entity in — fails open, which is how 40-odd entities came to be readable across every
    /// council in the first place.
    /// </para>
    /// <para>
    /// <c>TenantId</c> is a shadow property: it exists in the model and the database but not
    /// on the entity classes. That keeps 40 entity files untouched and, more importantly,
    /// means application code cannot set it. It is stamped once, centrally, on insert.
    /// </para>
    /// </remarks>
    internal static class TenantModelConfiguration
    {
        /// <summary>Name of the shadow tenant column.</summary>
        internal const string TenantIdProperty = "TenantId";

        /// <summary>
        /// Entity types that are deliberately not tenant-scoped, each for a stated reason.
        /// </summary>
        private static readonly IReadOnlyDictionary<Type, string> Exemptions = new Dictionary<Type, string>
        {
            // --- the tenancy mechanism itself ---
            [typeof(Tenant)] = "Is the tenant. Platform administration reads across all of them.",
            [typeof(ProductKey)] = "Licences a tenant; already carries its own TenantId and is managed by SuperAdmin across tenants.",

            // --- identity and authorization ---
            // UserAccount already has a real TenantId property, so it is filtered through
            // that rather than a shadow one; adding a second tenant column would be wrong.
            [typeof(UserAccount)] = "Already has a first-class TenantId property.",
            [typeof(User)] = "Legacy duplicate of UserAccount; unused by the authorization path.",
            [typeof(Role)] = "Role definitions are platform-wide; assignment is per user, and users are tenant-scoped.",
            [typeof(UserRole)] = "Joins a tenant-scoped user to a platform-wide role.",
            [typeof(ControllerAction)] = "Describes the application's own endpoints, discovered at startup.",
            [typeof(RolePermission)] = "Grants a platform-wide role an application endpoint.",

            // --- shared public geography ---
            // Municipalities and wards are South African government structures. Several
            // councils sit inside the same municipality and ward, and none of this is
            // private, so duplicating it per tenant would be wrong as well as wasteful.
            [typeof(Municipality)] = "Public government geography, shared across councils.",
            [typeof(Ward)] = "Public government geography, shared across councils.",

            // --- shared public officeholders ---
            // A municipal ward councillor commonly represents communities falling under more
            // than one traditional council. Registering the same person once per council
            // would duplicate them with no link between the copies, and their term history
            // and referred matters would fragment across councils. So the councillor and the
            // wards they hold are shared, like the geography they are elected to.
            //
            // Sharing them is not the same as showing them to everyone. Visibility is
            // decided by TraditionalCouncilMunicipalWard, which IS tenant-scoped: a council
            // declares the municipal wards its communities fall within, and sees the
            // councillors representing those wards. CouncillorService applies that filter -
            // it is not a query filter, because it depends on the tenant's declared wards
            // rather than on a column.
            [typeof(Councillor)] = "Public officeholder; represents communities across several councils. Visibility is scoped by TraditionalCouncilMunicipalWard.",
            [typeof(CouncillorWard)] = "Joins a shared councillor to a shared ward; cannot belong to one council.",
            [typeof(CouncillorChange)] = "History of a shared councillor; a tenant-scoped history would fragment across the councils that share them.",
        };

        /// <summary>
        /// Adds the tenant column, index and query filter to every non-exempt entity, and the
        /// council conjunct to those entities <see cref="CouncilModelConfiguration"/> confines.
        /// </summary>
        /// <param name="modelBuilder">The model being built.</param>
        /// <param name="tenantFilter">
        /// Expression producing the tenant to filter on, and whether filtering is suppressed.
        /// Supplied by the context so the values are read per query rather than baked in.
        /// </param>
        /// <param name="councilFilter">
        /// Supplies the council a confined user is held to. Applied here rather than in a
        /// configuration of its own because EF Core 8 allows an entity type exactly one query
        /// filter: a second <c>HasQueryFilter</c> call replaces the first silently, so a
        /// council filter added separately would have discarded tenant isolation altogether.
        /// </param>
        internal static void ApplyTenantIsolation(
            ModelBuilder modelBuilder,
            ITenantFilterSource tenantFilter,
            ICouncilFilterSource councilFilter)
        {
            ArgumentNullException.ThrowIfNull(modelBuilder);
            ArgumentNullException.ThrowIfNull(tenantFilter);
            ArgumentNullException.ThrowIfNull(councilFilter);

            foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
            {
                var clrType = entityType.ClrType;

                if (clrType == null || entityType.IsOwned() || Exemptions.ContainsKey(clrType))
                {
                    continue;
                }

                var builder = modelBuilder.Entity(clrType);

                builder.Property<Guid>(TenantIdProperty);

                // Every tenant-scoped query filters on this column, so it has to be indexed
                // or the filter turns every read into a scan.
                builder.HasIndex(TenantIdProperty);

                builder.HasQueryFilter(BuildFilter(clrType, tenantFilter, councilFilter));
            }

            // UserAccount has a real, nullable TenantId. Filter on that instead, so an
            // administrator only sees users belonging to their own council.
            modelBuilder.Entity<UserAccount>().HasQueryFilter(
                u => tenantFilter.IsSuppressed
                     || u.TenantId == null
                     || u.TenantId == tenantFilter.TenantId);
        }

        /// <summary>
        /// Indicates whether an entity type is tenant-scoped under this configuration.
        /// </summary>
        /// <param name="clrType">The entity type to test.</param>
        internal static bool IsTenantScoped(Type clrType)
            => clrType != null && !Exemptions.ContainsKey(clrType);

        /// <summary>
        /// Returns the exemptions and their reasons, for diagnostics and documentation.
        /// </summary>
        internal static IReadOnlyDictionary<Type, string> GetExemptions() => Exemptions;

        /// <summary>
        /// Builds <c>e =&gt; source.IsSuppressed || EF.Property&lt;Guid&gt;(e, "TenantId") == source.TenantId</c>
        /// for the given entity type.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Built as an expression tree because the entity type is only known at runtime.
        /// The filter reads <paramref name="source"/> rather than capturing a tenant value,
        /// so the single cached model serves every request with its own tenant.
        /// </para>
        /// <para>
        /// For a council-scoped entity the council conjunct is <b>ANDed</b> on, so the two
        /// scopes compose rather than compete: a confined clerk must satisfy both, and
        /// suppressing one does not lift the other.
        /// </para>
        /// </remarks>
        private static LambdaExpression BuildFilter(
            Type clrType, ITenantFilterSource source, ICouncilFilterSource councilSource)
        {
            var entity = Expression.Parameter(clrType, "e");

            var tenantColumn = Expression.Call(
                typeof(EF),
                nameof(EF.Property),
                new[] { typeof(Guid) },
                entity,
                Expression.Constant(TenantIdProperty));

            var sourceConstant = Expression.Constant(source, typeof(ITenantFilterSource));

            var suppressed = Expression.Property(sourceConstant, nameof(ITenantFilterSource.IsSuppressed));
            var currentTenant = Expression.Property(sourceConstant, nameof(ITenantFilterSource.TenantId));

            Expression body = Expression.OrElse(suppressed, Expression.Equal(tenantColumn, currentTenant));

            if (CouncilModelConfiguration.TryBuildCouncilPredicate(
                    clrType, entity, councilSource, out var councilPredicate))
            {
                body = Expression.AndAlso(body, councilPredicate);
            }

            return Expression.Lambda(body, entity);
        }
    }

    /// <summary>
    /// Supplies the values a tenant query filter reads at query time.
    /// </summary>
    /// <remarks>
    /// A small indirection so the compiled filter holds a stable reference whose properties
    /// are evaluated per query, instead of a tenant value captured when the model was built.
    /// EF Core caches one model per context type, so a captured value would pin every request
    /// to whichever tenant happened to build the model first.
    /// </remarks>
    public interface ITenantFilterSource
    {
        /// <summary>Gets the tenant to filter on. <see cref="Guid.Empty"/> matches nothing.</summary>
        Guid TenantId { get; }

        /// <summary>Gets a value indicating whether filtering is suppressed.</summary>
        bool IsSuppressed { get; }
    }
}
