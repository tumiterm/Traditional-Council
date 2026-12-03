// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 13:06 PM
// Purpose:         Defines the Councillor Class

#region Usings
using ForekBase.Domain.Entities.Common;
using System.ComponentModel.DataAnnotations;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// A municipal councillor: an elected ward councillor or a proportional representation
    /// councillor.
    /// </summary>
    /// <remarks>
    /// Tenant-scoped, unlike <see cref="Municipality"/> and <see cref="Ward"/>, which are
    /// shared public geography. That is a live question rather than a settled decision - a
    /// ward councillor commonly represents an area spanning more than one traditional
    /// council, and a tenant-scoped row cannot be seen by the others. See the open question
    /// in REQUIREMENTS-COUNCILLOR.md.
    /// </remarks>
    [Table("Councillor", Schema = "MasterData")]
    public class Councillor : IEntity, IPerson
    {
        public Guid Id { get; set; } = Guid.NewGuid();

        public eTitle Title { get; set; }

        [MaxLength(100)]
        public string LastName { get; set; }

        [MaxLength(100)]
        public string FullName { get; set; }

        /// <summary>
        /// Gets or sets the councillor's South African ID or passport number.
        /// </summary>
        /// <remarks>
        /// Uniquely indexed <b>per tenant, over active councillors only</b> - see
        /// <c>ApplicationDbContext</c>. A filtered index rather than a plain one because the
        /// same person may legitimately appear again for a later term: the requirement is to
        /// prevent duplicate <i>active</i> records, not to forbid a second term.
        /// </remarks>
        [MaxLength(32)]
        public string IdNumber { get; set; }

        /// <summary>
        /// Gets or sets the councillor's ID number, under the name the rest of the system
        /// uses.
        /// </summary>
        /// <remarks>
        /// Councillor spells the column <c>IdNumber</c> while CommunityMember and Chief use
        /// <c>IDNumber</c>. Rather than rename a live column, this maps the shared
        /// <see cref="IPerson"/> name onto the existing one. It is not persisted — EF would
        /// otherwise create a second, duplicate column.
        /// </remarks>
        [NotMapped]
        public string IDNumber
        {
            get => IdNumber;
            set => IdNumber = value;
        }
        public eGender Gender { get; set; }
        public eSouthAfricanRace Race { get; set; }
        public eCouncillorType CouncillorType { get; set; }

        /// <summary>
        /// Gets or sets the councillor's political party, or null where they stand as an
        /// independent.
        /// </summary>
        /// <remarks>
        /// Independent status is the absence of a party, not a party called "Independent" -
        /// so that filtering by affiliation can tell the two apart. Requirement 11 asks for
        /// both and this holds only the party; the independent flag is Phase B.
        /// </remarks>
        [MaxLength(150)]
        public string? PartyAffiliation { get; set; }

        [MaxLength(30)]
        public string? ContactNumber { get; set; }

        [MaxLength(256)]
        public string? Email { get; set; }
        public Guid MunicipalityId { get; set; } 
        public Municipality Municipality { get; set; } 
        /// <summary>
        /// Gets or sets the date the councillor was elected or appointed. Optional.
        /// </summary>
        /// <remarks>
        /// Requirement 12. Separate from <see cref="TermStartDate"/> on purpose: a councillor
        /// elected in November commonly takes office in December, and only the second of
        /// those was being recorded.
        /// </remarks>
        public DateTime? ElectionDate { get; set; }

        public DateTime TermStartDate { get; set; }
        public DateTime? TermEndDate { get; set; }
        public eAppointmentStatus AppointmentStatus { get; set; }
        /// <summary>
        /// The municipal electoral wards this councillor represents, past and present.
        /// </summary>
        public ICollection<CouncillorWard> WardAssignments { get; set; } = new List<CouncillorWard>();

        /// <summary>
        /// Every recorded change to this councillor's standing or party.
        /// </summary>
        public ICollection<CouncillorChange> Changes { get; set; } = new List<CouncillorChange>();

        // ForcedWardFK is gone.
        //
        // It was a non-nullable Guid with no foreign key and no navigation, so it could hold
        // a ward in another municipality or a value that was not a ward at all - and being
        // non-nullable, it forced every PR councillor to carry one. CouncillorWard replaces
        // it with a real relationship that also records when an assignment began and ended.
        //
        // The migration backfills any value that points at a real ward into a CouncillorWard
        // row before dropping the column, so no assignment is lost.

        #region IEntity

        public string CreatedBy { get; set; } = "System";

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public string ModifiedBy { get; set; } = "System";

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Gets or sets whether this is a current councillor record.
        /// </summary>
        /// <remarks>
        /// Defaults to true, as every other entity's does. Without the default a councillor
        /// created without the service setting it explicitly would be born inactive - and the
        /// duplicate index below is filtered on this column, so an inactive row would also
        /// escape the duplicate rule.
        /// </remarks>
        public bool IsActive { get; set; } = true;

        public string Version { get; set; } = "1.0.0";

        #endregion
    }
}
