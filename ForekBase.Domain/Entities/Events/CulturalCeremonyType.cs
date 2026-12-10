// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CulturalCeremonyType Class

#region Usings
using ForekBase.Domain.Entities.Common;

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities.Events
{
    /// <summary>
    /// A kind of ceremony a council's villages hold.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This replaces <c>eCulturalCeremonyType</c> as the thing an event points at. The enum
    /// could not be configured - adding a ceremony meant a code change and a deployment, and
    /// the ordinals are what stored events held, so nothing could be reordered either. The
    /// standard list it is seeded from is
    /// <see cref="Enums.CulturalCeremonyRules.SeededCeremonies"/>, which the migration, the
    /// startup seeder and the service all read, so the seeded rows and a council's own
    /// additions cannot drift.
    /// </para>
    /// <para>
    /// A table without a screen would be an enum with a slower lookup - the argument
    /// <see cref="CouncilPosition"/> records for council positions - so this arrives with the
    /// screen that maintains it.
    /// </para>
    /// <para>
    /// <see cref="TraditionalCouncilId"/> is null for the ceremonies every council starts with
    /// and set for one a council added itself: the same shared-when-null arrangement
    /// <c>ServiceProviders</c> uses, enforced by the same query filter. A council in QwaQwa and
    /// one in Venda do not hold the same ceremonies, and neither a developer nor a seed list
    /// should be deciding which: a council retires what it does not hold and adds what it does.
    /// </para>
    /// </remarks>
    [Table("CulturalCeremonyType", Schema = "Events")]
    public class CulturalCeremonyType : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the ceremony type.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the ceremony's name, as a council reads it.</summary>
        [Required]
        [MaxLength(150)]
        public string Name { get; set; }

        /// <summary>Gets or sets what the ceremony is, for somebody who does not know.</summary>
        [MaxLength(500)]
        public string Description { get; set; }

        /// <summary>Gets or sets the order the ceremony is listed in.</summary>
        /// <remarks>
        /// Neither alphabetical nor the order rows were created: a council reads its ceremonies
        /// in something like the order of a life. The seeded orders leave gaps of ten so a
        /// council can slot its own between two of them without renumbering anything.
        /// </remarks>
        public int DisplayOrder { get; set; }

        /// <summary>
        /// Gets or sets whether this ceremony came from the standard list.
        /// </summary>
        /// <remarks>
        /// A system ceremony cannot be deleted, because stored events point at it. It is
        /// retired instead, which takes it out of the picker and leaves the events that already
        /// name it readable.
        /// </remarks>
        public bool IsSystem { get; set; }

        /// <summary>
        /// Gets or sets the ordinal of the enum member this row replaced, where it replaced
        /// one.
        /// </summary>
        /// <remarks>
        /// Kept so the migration that moved events off <c>eCulturalCeremonyType</c> can be
        /// read, re-run and audited. Null for the seven ceremonies the enum never had, and for
        /// anything a council adds itself.
        /// </remarks>
        public int? LegacyOrdinal { get; set; }

        /// <summary>
        /// Gets or sets the traditional council this ceremony belongs to, or
        /// <see langword="null"/> when every council in the tenant holds it.
        /// </summary>
        /// <remarks>
        /// Null means shared, as it does for a service provider with no village: the standard
        /// list is every council's. A council's own addition carries that council, and
        /// <c>RefuseCouncilEscape</c> keeps a confined user from moving a row across the line
        /// in either direction - neither taking a shared ceremony out of the other councils'
        /// reach nor handing their own to everybody.
        /// </remarks>
        public Guid? TraditionalCouncilId { get; set; }

        /// <summary>Gets or sets the events of this kind.</summary>
        public ICollection<CulturalEvent> Events { get; set; } = new List<CulturalEvent>();

        /// <inheritdoc/>
        public string CreatedBy { get; set; } = "System";

        /// <inheritdoc/>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <inheritdoc/>
        public string ModifiedBy { get; set; } = "System";

        /// <inheritdoc/>
        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets whether the ceremony is offered when registering an event.
        /// </summary>
        /// <remarks>
        /// Retiring a ceremony is how a council takes one out of use. Events that already name
        /// it keep it; it simply stops being offered.
        /// </remarks>
        public bool IsActive { get; set; } = true;

        /// <inheritdoc/>
        public string Version { get; set; } = "1.0.0";
    }
}
