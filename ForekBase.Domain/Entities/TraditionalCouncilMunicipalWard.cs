// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the TraditionalCouncilMunicipalWard Class

#region Usings
using ForekBase.Domain.Entities.Common;
using Microsoft.EntityFrameworkCore;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// A municipal electoral ward that a traditional council's communities fall within.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This is what decides which councillors a council can see. <see cref="Councillor"/> and
    /// <see cref="CouncillorWard"/> are shared across every tenant, so without this a council
    /// would see every councillor in the country. A council declares the municipal wards its
    /// communities fall within, and sees the councillors who represent those wards.
    /// </para>
    /// <para>
    /// <b>Tenant-scoped</b>, unlike the two entities it joins: which wards matter to a
    /// council is that council's own business, and two councils may legitimately claim the
    /// same ward - which is the whole point, since a ward councillor can represent
    /// communities under several councils.
    /// </para>
    /// <para>
    /// A municipal ward is not a traditional ward. Traditional structure is
    /// <see cref="VillageSection"/> with <c>eVillageSectionType.TraditionalWard</c>, and the
    /// two sets of boundaries need not agree - which is exactly why this relationship has to
    /// be declared rather than derived.
    /// </para>
    /// </remarks>
    [Table("TraditionalCouncilMunicipalWard", Schema = "MasterData")]
    [Index(nameof(TraditionalCouncilId), nameof(WardId), IsUnique = true)]
    public class TraditionalCouncilMunicipalWard : IEntity
    {
        /// <summary>Gets or sets the unique identifier for the relationship.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>Gets or sets the traditional council.</summary>
        public Guid TraditionalCouncilId { get; set; }

        /// <summary>Gets or sets the council this relationship belongs to.</summary>
        public TraditionalCouncil TraditionalCouncil { get; set; }

        /// <summary>Gets or sets the municipal electoral ward.</summary>
        public Guid WardId { get; set; }

        /// <summary>Gets or sets the ward the council's communities fall within.</summary>
        public Ward Ward { get; set; }

        /// <summary>
        /// Gets or sets a note on the relationship - which villages or sections fall in this
        /// ward, for instance. Optional.
        /// </summary>
        [MaxLength(512)]
        public string? Notes { get; set; }

        #region IEntity

        /// <summary>A short label for the relationship, for the generic repository.</summary>
        [MaxLength(200)]
        public string Name { get; set; }

        public string CreatedBy { get; set; } = "System";

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public string ModifiedBy { get; set; } = "System";

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;

        public string Version { get; set; } = "1.0.0";

        #endregion
    }
}
