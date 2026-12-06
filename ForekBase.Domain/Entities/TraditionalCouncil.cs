// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 12:24 PM
// Purpose:         Defines the TraditionalCouncil Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Defines the TraditionalCouncil class
    /// </summary>
    /// <remarks>
    /// <para>
    /// A council and a <see cref="Tenant"/> are not the same thing, although in a
    /// single-council installation they describe the same organisation. The tenant is the
    /// subscription that licences the software and owns the rows; the council is the
    /// customary body recognised by the province, with a chief, a jurisdiction and an
    /// establishment history. The link between them is the shadow <c>TenantId</c> column
    /// that tenant isolation stamps on every row of this table, which is why there is no
    /// <c>TenantId</c> property here — application code must not be able to set it.
    /// </para>
    /// <para>
    /// <see cref="ChiefId"/> is uniquely indexed <b>over occupied positions only</b> — a
    /// chief leads exactly one council, but any number of councils may be vacant at once, so
    /// the index is filtered on <c>ChiefId IS NOT NULL</c> and lives in
    /// <c>ApplicationDbContext</c> with the others. The reference number and the name are
    /// uniquely indexed per tenant, there too, because those indexes need the shadow tenant
    /// column.
    /// </para>
    /// </remarks>
    [Table("TraditionalCouncil", Schema = "MasterData")]
    public class TraditionalCouncil : IEntity
    {
        /// <summary>
        /// Gets or sets the council's unique reference number.
        /// </summary>
        /// <remarks>
        /// Assigned by the council where it already has one, generated otherwise. Unique per
        /// tenant and never reused, so it is safe to quote on correspondence and permits.
        /// </remarks>
        [Required, MaxLength(32)]
        public string ReferenceNumber { get; set; }

        /// <summary>
        /// Gets or sets a further name the council is known by. Optional.
        /// </summary>
        /// <remarks>
        /// Councils are commonly known by a second name - an older name, a clan name, or the
        /// spelling used in the gazette as against the one in daily use. Searches match it as
        /// well as <see cref="Name"/>.
        /// </remarks>
        [MaxLength(200)]
        public string? AlternativeName { get; set; }

        /// <summary>
        /// Gets or sets the reference of the instrument that recognised or established the
        /// council - a proclamation, gazette or departmental notice. Optional.
        /// </summary>
        [MaxLength(128)]
        public string? RecognitionReference { get; set; }

        /// <summary>
        /// Gets or sets the date the council was officially recognised. Optional.
        /// </summary>
        /// <remarks>
        /// Separate from <see cref="EstablishedDate"/>: a council often exists customarily
        /// for generations before the state recognises it in writing.
        /// </remarks>
        public DateTime? RecognitionDate { get; set; }

        /// <summary>
        /// Gets or sets the council's administrative standing.
        /// </summary>
        /// <remarks>
        /// The authoritative state. <see cref="IsActive"/> is kept in step with it
        /// (<c>true</c> only while <see cref="eCouncilStatus.Active"/>) so the generic
        /// repository and any <c>IsActive</c> filter still read correctly, but the three
        /// states cannot be expressed by a flag alone.
        /// </remarks>
        public eCouncilStatus Status { get; set; } = eCouncilStatus.Active;

        /// <summary>
        /// Gets or sets when <see cref="Status"/> was last changed. Optional.
        /// </summary>
        public DateTime? StatusChangedOn { get; set; }

        /// <summary>
        /// Gets or sets why <see cref="Status"/> was last changed. Optional.
        /// </summary>
        /// <remarks>
        /// Required by the service when suspending or deactivating, because a council put out
        /// of operation without a recorded reason cannot be answered for later.
        /// </remarks>
        [MaxLength(512)]
        public string? StatusReason { get; set; }

        /// <summary>
        /// Gets or sets the office associated with the Traditional Council.
        /// </summary>
        public TraditionalCouncilOffice Office { get; set; }

        /// <summary>
        /// Gets or sets the province in which the Traditional Council is located.
        /// </summary>
        public eProvince Province { get; set; }

        /// <summary>
        /// Gets or sets the district where the Traditional Council operates. This property is optional.
        /// </summary>
        [MaxLength(128)]
        public string? District { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the associated municipality.
        /// </summary>
        public Guid MunicipalityId { get; set; }

        /// <summary>
        /// Gets or sets the municipality entity related to the Traditional Council.
        /// </summary>
        public Municipality Municipality { get; set; }

        /// <summary>
        /// Gets or sets the identifier of the chief who holds this council's leadership
        /// position, or <see langword="null"/> while the position is vacant.
        /// </summary>
        /// <remarks>
        /// <para>
        /// Nullable since Chief Phase C. It was required, which meant <b>the position could
        /// not be vacated</b>: ending a chief's term of office left the council still naming
        /// them as its leader, so a retired chief kept the council's jurisdiction and a
        /// recognised successor could not be installed. The development database had exactly
        /// this — a council led, on paper, by a retired chief.
        /// </para>
        /// <para>
        /// A council is still established <i>with</i> a leader; it is only later that the
        /// seat can fall empty. See <c>IChiefService.InstallLeaderAsync</c>, which is the
        /// only way the seat changes hands, and <see cref="LeadershipChanges"/>, which
        /// records every time it does.
        /// </para>
        /// </remarks>
        public Guid? ChiefId { get; set; }

        /// <summary>
        /// Gets or sets the chief holding this council's leadership position, if any.
        /// </summary>
        public Chief Chief { get; set; }

        /// <summary>
        /// Every time this council's leadership position changed hands or fell vacant.
        /// </summary>
        /// <remarks>
        /// Requirements 27 and 74: the history belongs to the <b>position</b>, which outlives
        /// whoever holds it, so it cannot hang off a chief. Append-only.
        /// </remarks>
        public ICollection<CouncilLeadershipChange> LeadershipChanges { get; set; }
            = new List<CouncilLeadershipChange>();

        /// <summary>
        /// Gets or sets the specific region within the province where the Traditional Council operates (e.g., Ehlanzeni).
        /// </summary>
        [MaxLength(128)]
        public string Region { get; set; }

        /// <summary>
        /// Gets or sets the area covered by the Traditional Council.
        /// </summary>
        [MaxLength(200)]
        public string Area { get; set; }

        /// <summary>
        /// Gets or sets the date on which the Traditional Council was established.
        /// </summary>
        public DateTime EstablishedDate { get; set; }

        /// <summary>
        /// Gets or sets the collection of council members belonging to the Traditional Council.
        /// </summary>
        public ICollection<TraditionalCouncilMembers> CouncilMembers { get; set; }

        /// <summary>
        /// Gets or sets the collection of villages under the jurisdiction of the Traditional Council.
        /// </summary>
        public ICollection<Village> Villages { get; set; }

        /// <summary>
        /// The municipal electoral wards this council's communities fall within.
        /// </summary>
        /// <remarks>
        /// Declared, not derived: municipal ward boundaries and traditional boundaries need
        /// not agree. This is what decides which of the shared councillor records this
        /// council can see.
        /// </remarks>
        public ICollection<TraditionalCouncilMunicipalWard> MunicipalWards { get; set; } = new List<TraditionalCouncilMunicipalWard>();

        /// <summary>
        /// Named successors to this council's leadership position, past and proposed.
        /// </summary>
        public ICollection<ChiefSuccession> Successions { get; set; } = new List<ChiefSuccession>();

        /// <summary>
        /// Gets or sets the path or URL to the Traditional Council's logo. This property is optional.
        /// </summary>
        [MaxLength(256)]
        public string? Logo { get; set; }

        /// <summary>
        /// Gets or sets the contact details associated with the Traditional Council.
        /// </summary>
        public Contact Contact { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the associated contact details. This property is optional.
        /// </summary>
        public Guid? ContactId { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the Village.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the official name of the council. Unique per tenant.
        /// </summary>
        [Required, MaxLength(200)]
        public string Name { get; set; }

        /// <summary>
        /// The username or identifier of the user who created the village record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the village record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the village record is currently active.
        /// </summary>
        public bool IsActive { get; set; } = true;

        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion
    }
}
