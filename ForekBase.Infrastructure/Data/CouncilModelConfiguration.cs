// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CouncilModelConfiguration class

#region Usings
using ForekBase.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
#endregion

namespace ForekBase.Infrastructure.Data
{
    /// <summary>
    /// Confines a council-scoped user to their own council, by adding a council conjunct to
    /// the global query filter of the entities named below.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>This list is an allow-list, and that is the opposite of the tenant exemption list
    /// on purpose.</b> Tenant isolation fails safe by scoping everything not explicitly
    /// named, because a tenant is a hard boundary between customers. Council scoping cannot
    /// work that way: most entities have no council column at all, and several that do are
    /// reached indirectly (a resident's council follows their village; a chief's council is
    /// recorded the other way round, on <c>TraditionalCouncil.ChiefId</c>). So each entity is
    /// opted in once its column and its meaning have both been checked, and the list says
    /// which module the entity belongs to.
    /// </para>
    /// <para>
    /// This slice covers Module 03 only. That is the point: it proves the mechanism on the
    /// module with the most coverage, and the remaining modules are then additions to this
    /// dictionary rather than a redesign. The names left out deliberately, and why:
    /// </para>
    /// <list type="bullet">
    /// <item><description>
    /// <c>Village</c> carries a council and would scope cleanly, but it is read by Modules 01,
    /// 02 and 04, so adding it changes those modules' behaviour and belongs with their pass.
    /// </description></item>
    /// <item><description>
    /// <c>TraditionalCouncilMunicipalWard</c> carries a council, but councillor visibility is
    /// already derived from it in application code, so scoping it needs that path read first.
    /// </description></item>
    /// <item><description>
    /// <c>CouncilPosition</c> is configured per tenant, not per council — it has no council
    /// column, and a query filter cannot invent one.
    /// </description></item>
    /// <item><description>
    /// <c>CouncilMemberResponsibility</c> hangs off a membership rather than a council, so it
    /// is reached through an entity that is already filtered.
    /// </description></item>
    /// </list>
    /// <para>
    /// A filter confines reads. It does nothing about writes — EF Core does not apply query
    /// filters to inserts, so a scoped clerk could still post another council's identifier
    /// into a form. <c>ApplicationDbContext.RefuseCouncilEscape</c> is the other half, and the
    /// two are meant to be read together.
    /// </para>
    /// </remarks>
    internal static class CouncilModelConfiguration
    {
        /// <summary>
        /// Entity types confined to a user's council, mapped to the property carrying the
        /// council. Every entry is accompanied by the module it belongs to.
        /// </summary>
        private static readonly IReadOnlyDictionary<Type, string> CouncilScoped = new Dictionary<Type, string>
        {
            // --- Module 03: the council, its membership and its leadership ---

            // The council itself is keyed on its own primary key, not a foreign key. Without
            // it a confined clerk would still be offered every council in the register's
            // picker and would select one only to be shown an empty screen.
            [typeof(Domain.Entities.TraditionalCouncil)] = nameof(Domain.Entities.TraditionalCouncil.Id),

            [typeof(TraditionalCouncilMembers)] = nameof(TraditionalCouncilMembers.TraditionalCouncilId),
            [typeof(CouncilMemberPosition)] = nameof(CouncilMemberPosition.TraditionalCouncilId),
            [typeof(CouncilCompositionRule)] = nameof(CouncilCompositionRule.TraditionalCouncilId),
            [typeof(CouncilLeadershipChange)] = nameof(CouncilLeadershipChange.TraditionalCouncilId),
            [typeof(ChiefSuccession)] = nameof(ChiefSuccession.TraditionalCouncilId),
            [typeof(TraditionalCouncilOffice)] = nameof(TraditionalCouncilOffice.TraditionalCouncilId),

            // Requirements 22 and 23. Added with the tables rather than after them: a
            // committee is one council's own body, and the seat row carries a denormalised
            // council precisely so this filter has something on the row to read.
            [typeof(CouncilCommittee)] = nameof(CouncilCommittee.TraditionalCouncilId),
            [typeof(CouncilCommitteeMember)] = nameof(CouncilCommitteeMember.TraditionalCouncilId),
        };

        /// <summary>
        /// Indicates whether an entity type is confined to a user's council.
        /// </summary>
        /// <param name="clrType">The entity type to test.</param>
        internal static bool IsCouncilScoped(Type clrType)
            => clrType != null && CouncilScoped.ContainsKey(clrType);

        /// <summary>
        /// Returns the name of the property carrying the council for an entity type, or
        /// <see langword="null"/> when the type is not council-scoped.
        /// </summary>
        /// <param name="clrType">The entity type to look up.</param>
        internal static string GetCouncilProperty(Type clrType)
            => clrType != null && CouncilScoped.TryGetValue(clrType, out var property) ? property : null;

        /// <summary>
        /// Returns the council-scoped types and their council property, for diagnostics,
        /// documentation and tests.
        /// </summary>
        internal static IReadOnlyDictionary<Type, string> GetCouncilScoped() => CouncilScoped;

        /// <summary>
        /// Builds <c>source.IsSuppressed || !source.IsScoped || e.&lt;council&gt; == source.CouncilId</c>
        /// for the given entity type, or returns <see langword="false"/> when the type is not
        /// council-scoped.
        /// </summary>
        /// <param name="clrType">The entity type the predicate is for.</param>
        /// <param name="entity">The query filter's entity parameter, shared with the tenant conjunct.</param>
        /// <param name="source">Supplies the council to compare against, read per query.</param>
        /// <param name="predicate">The predicate body, when one was built.</param>
        /// <returns><see langword="true"/> when a predicate was built.</returns>
        /// <remarks>
        /// <c>!IsScoped</c> is what keeps an administrator working: an account with no council
        /// is not confined, so the conjunct is satisfied for every row and the filter collapses
        /// back to the tenant one. It is checked before the comparison rather than relying on
        /// a null council, because <see cref="Guid.Empty"/> would otherwise match nothing and
        /// an administrator would see an empty application.
        /// </remarks>
        internal static bool TryBuildCouncilPredicate(
            Type clrType,
            ParameterExpression entity,
            ICouncilFilterSource source,
            out Expression predicate)
        {
            ArgumentNullException.ThrowIfNull(entity);
            ArgumentNullException.ThrowIfNull(source);

            predicate = null;

            var propertyName = GetCouncilProperty(clrType);

            if (propertyName == null)
            {
                return false;
            }

            var sourceConstant = Expression.Constant(source, typeof(ICouncilFilterSource));

            var suppressed = Expression.Property(sourceConstant, nameof(ICouncilFilterSource.IsSuppressed));
            var isScoped = Expression.Property(sourceConstant, nameof(ICouncilFilterSource.IsScoped));
            var councilId = Expression.Property(sourceConstant, nameof(ICouncilFilterSource.CouncilId));

            var matches = Expression.Equal(Expression.Property(entity, propertyName), councilId);

            predicate = Expression.OrElse(
                suppressed,
                Expression.OrElse(Expression.Not(isScoped), matches));

            return true;
        }
    }

    /// <summary>
    /// Supplies the values a council query filter reads at query time.
    /// </summary>
    /// <remarks>
    /// Separate from <see cref="ITenantFilterSource"/> and for the same reason it exists: EF
    /// Core caches one model per context type, so the compiled filter must hold a stable
    /// reference whose properties are read per query rather than a council value captured
    /// when the model was first built.
    /// </remarks>
    public interface ICouncilFilterSource
    {
        /// <summary>Gets the council to filter on. Only meaningful when <see cref="IsScoped"/> is true.</summary>
        Guid CouncilId { get; }

        /// <summary>Gets a value indicating whether the current operation is confined to one council.</summary>
        bool IsScoped { get; }

        /// <summary>Gets a value indicating whether council filtering is suppressed.</summary>
        bool IsSuppressed { get; }
    }
}
