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
    /// The first slice covered Module 03 only, to prove the mechanism on the module with the
    /// most coverage; the second adds the places and the people in them -
    /// <c>Village</c>, <c>VillageSection</c>, <c>CommunityMember</c> and the municipal ward
    /// declarations - which is what the first slice deferred. Both of the deferrals it recorded
    /// have now been settled, and the reasons are kept beside the entries themselves.
    /// </para>
    /// <para>
    /// What is still left out deliberately, and why:
    /// </para>
    /// <list type="bullet">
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

            // --- The places, and the people living in them ---

            // A village belongs to exactly one council and always has. It was left out of the
            // first slice because Modules 01, 02 and 04 read it, and changing what they see is
            // the point rather than a side effect - so it waited for a pass that says so.
            [typeof(Village)] = nameof(Village.TraditionalCouncilId),

            // Both of these carry a denormalised council stamped from their village by
            // ApplicationDbContext.StampCouncilFromOwner. The column exists so that this
            // filter has something on the row to read: the alternative, reaching through the
            // required Village navigation, makes the scoping a consequence of EF's inner join
            // rather than a property of the data.
            [typeof(VillageSection)] = nameof(VillageSection.TraditionalCouncilId),
            [typeof(CommunityMember)] = nameof(CommunityMember.TraditionalCouncilId),

            // --- Module 04: councillors, reached through the wards a council declares ---

            // CouncillorService already scopes councillors by the wards the council declared,
            // and says so in a comment: "A council that has declared no municipal wards sees
            // no councillors." That was not true. The query it derives the ward list from
            // filters on IsActive and nothing else, so it was reading every declaration in the
            // tenant and every council saw every councillor. Opting this row in is what makes
            // the rule the code already states hold.
            [typeof(TraditionalCouncilMunicipalWard)] = nameof(TraditionalCouncilMunicipalWard.TraditionalCouncilId),

            // --- The businesses offering services ---

            // A provider registered in a village is that council's, derived from the village
            // like a resident's. A provider with no village is SHARED, and that is why this
            // entry is also in SharedWhenNull below: an undertaker or a contractor from town
            // belongs to no council, and requiring a village of them would mean inventing one.
            [typeof(ServiceProviders)] = nameof(ServiceProviders.TraditionalCouncilId),

            // --- Cultural life: ceremonies, and the initiation of young men ---

            // An event is held in a village, so its council is that village's. Nothing scoped
            // these before and every council saw every other council's ceremonies, which is
            // not a leak of anything secret so much as a register that cannot be used: a clerk
            // looking for next month's events read the whole province's.
            [typeof(Domain.Entities.Events.CulturalEvent)]
                = nameof(Domain.Entities.Events.CulturalEvent.TraditionalCouncilId),

            // A school stands in one village and operates under one council's authority. The
            // register records a practice number, a permit and an approval, so being able to
            // see - and approve - another council's school is the more serious half.
            [typeof(Domain.InitiationSchool)] = nameof(Domain.InitiationSchool.TraditionalCouncilId),

            // An initiate's council is not the school's but the initiate's own: a young man
            // from this council may be initiated at a school in the next one, and he remains
            // this council's responsibility while he is there. That is why the council follows
            // the community member and not InitiationSchoolId - which is optional in any case,
            // so a school-derived council would be missing exactly when an initiate has been
            // registered but not yet placed.
            [typeof(CircumcisionInitiate)] = nameof(CircumcisionInitiate.TraditionalCouncilId),

            // The kinds of ceremony a council holds. The standard list is SHARED - a null
            // council, like a provider with no village - and a ceremony a council adds itself
            // belongs to that council, so the entry is in SharedWhenNull below too. A council
            // in QwaQwa does not hold the ceremonies one in Venda holds, and the point of the
            // table is that neither has to see the other's additions in its own picker.
            [typeof(Domain.Entities.Events.CulturalCeremonyType)]
                = nameof(Domain.Entities.Events.CulturalCeremonyType.TraditionalCouncilId),
        };

        /// <summary>
        /// Council-scoped types whose council may be <see langword="null"/>, meaning the row is
        /// shared across every council in the tenant rather than hidden from all of them.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Without this, a null council would match nothing and the row would be invisible to
        /// every confined user — which for a provider means the burial record points at an
        /// undertaker the clerk handling it cannot see. "Not registered under a council" and
        /// "registered under a council that is not yours" are different facts and they need
        /// different answers.
        /// </para>
        /// <para>
        /// It is a short list on purpose. Sharing is right where the row is not any one
        /// council's property — the same reasoning that leaves municipalities, municipal wards
        /// and ward councillors out of the tenant exemption list's opposite. It would be quite
        /// wrong for a membership or a resident, where a missing council means something has
        /// gone wrong rather than that the row is everybody's.
        /// </para>
        /// </remarks>
        private static readonly IReadOnlySet<Type> SharedWhenNull = new HashSet<Type>
        {
            typeof(ServiceProviders),
            typeof(Domain.Entities.Events.CulturalCeremonyType),
        };

        /// <summary>
        /// Indicates whether a <see langword="null"/> council on this entity type means the row
        /// is shared with every council rather than hidden from all of them.
        /// </summary>
        /// <param name="clrType">The entity type to test.</param>
        internal static bool IsSharedWhenNull(Type clrType)
            => clrType != null && SharedWhenNull.Contains(clrType);

        /// <summary>
        /// Entity types whose council is not theirs to state but another row's, mapped to the
        /// foreign key naming that row and the type of row it names.
        /// </summary>
        /// <remarks>
        /// <para>
        /// These are the denormalised entries above. A resident's council is a fact about where
        /// they live, and a section's is a fact about the village it subdivides; neither is
        /// something a form should be able to assert. So the column is stamped from the row it
        /// follows centrally, in <c>ApplicationDbContext.StampCouncilFromOwner</c>, exactly as
        /// the shadow tenant column is - a column no caller can set is a column no caller can
        /// get wrong or forget.
        /// </para>
        /// <para>
        /// The owner is named rather than assumed because it is not always a village. Most of
        /// these rows are about a place, but an initiate is about a person: his council is the
        /// one he lives in, not the one whose school admitted him. Both owners carry a council
        /// of their own that is already stamped and already filtered, which is what makes them
        /// usable as a source - and <see cref="GetCouncilProperty"/> is where the stamp reads
        /// the owner's own council column from, so an owner must itself be council-scoped.
        /// </para>
        /// <para>
        /// Keeping the two dictionaries beside each other is deliberate: an entity added to the
        /// one below but not the one above would be stamped and never filtered, and an entity
        /// added above with a derived council but not below would be filtered on a column
        /// nothing maintains. <c>ApplicationDbContext.StampCouncilFromOwner</c> throws rather
        /// than skips when it finds either kind of drift, because a silent miss here is a row
        /// no council can read.
        /// </para>
        /// </remarks>
        private static readonly IReadOnlyDictionary<Type, CouncilSource> CouncilDerived
            = new Dictionary<Type, CouncilSource>
        {
            [typeof(VillageSection)] = new(nameof(VillageSection.VillageId), typeof(Village)),
            [typeof(CommunityMember)] = new(nameof(CommunityMember.VillageId), typeof(Village)),

            // The only village here that is optional. The stamp therefore has to do two things
            // for this one rather than one: derive the council when a village is given, and
            // clear it when the village is taken away, because a provider that has stopped
            // being registered in a village has stopped being that council's.
            [typeof(ServiceProviders)] = new(nameof(ServiceProviders.VillageId), typeof(Village)),

            // An event's village was optional and is now required, so that this derivation has
            // something to read on every row. See CulturalEvent.VillageId for why that is a
            // statement about events rather than a convenience for the filter.
            [typeof(Domain.Entities.Events.CulturalEvent)]
                = new(nameof(Domain.Entities.Events.CulturalEvent.VillageId), typeof(Village)),

            [typeof(Domain.InitiationSchool)]
                = new(nameof(Domain.InitiationSchool.VillageId), typeof(Village)),

            // The one that follows a person rather than a place, and the reason this dictionary
            // names its owner at all.
            [typeof(CircumcisionInitiate)]
                = new(nameof(CircumcisionInitiate.CommunityMemberId), typeof(CommunityMember)),
        };

        /// <summary>
        /// Returns the row an entity's council is derived from, or <see langword="null"/> when
        /// the entity states its own council.
        /// </summary>
        /// <param name="clrType">The entity type to look up.</param>
        internal static CouncilSource? GetCouncilSource(Type clrType)
            => clrType != null && CouncilDerived.TryGetValue(clrType, out var source) ? source : null;

        /// <summary>
        /// Returns the types whose council is derived from another row, for diagnostics,
        /// documentation and tests.
        /// </summary>
        internal static IReadOnlyDictionary<Type, CouncilSource> GetCouncilDerived() => CouncilDerived;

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

            var council = Expression.Property(entity, propertyName);

            // The column may be Guid or Guid?, and the comparison has to be written for the one
            // it is: comparing a Guid? to a Guid does not compile, and lifting the constant
            // would make the null case compare equal to nothing in SQL rather than be admitted.
            var isNullable = Nullable.GetUnderlyingType(council.Type) != null;

            Expression matches = isNullable
                ? Expression.Equal(council, Expression.Convert(councilId, council.Type))
                : Expression.Equal(council, councilId);

            // A shared row - one with no council - is everybody's. See SharedWhenNull.
            if (isNullable && IsSharedWhenNull(clrType))
            {
                matches = Expression.OrElse(
                    Expression.Equal(council, Expression.Constant(null, council.Type)),
                    matches);
            }

            predicate = Expression.OrElse(
                suppressed,
                Expression.OrElse(Expression.Not(isScoped), matches));

            return true;
        }
    }

    /// <summary>
    /// Names the row whose council another row's council is copied from.
    /// </summary>
    /// <param name="ForeignKey">The property on the entity naming the owning row.</param>
    /// <param name="Owner">
    /// The entity type the foreign key points at. It must itself be council-scoped, because the
    /// stamp reads its council through
    /// <see cref="CouncilModelConfiguration.GetCouncilProperty(Type)"/>.
    /// </param>
    internal readonly record struct CouncilSource(string ForeignKey, Type Owner);

    /// <summary>
    /// A disposable that does nothing, for a suppression there is no context to ask for.
    /// </summary>
    /// <remarks>
    /// The tenant and council contexts are both optional on the context — a migration, a
    /// design-time factory or a seeding run has neither — and "no context" already means
    /// "not filtered", so there is nothing to suppress. This saves the alternative, which is
    /// two nested null checks around a block that has to run either way.
    /// </remarks>
    internal sealed class NullScope : IDisposable
    {
        /// <summary>Gets the single instance; it holds no state.</summary>
        internal static readonly NullScope Instance = new();

        private NullScope()
        {
        }

        /// <inheritdoc />
        public void Dispose()
        {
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
