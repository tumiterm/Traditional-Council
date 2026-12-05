// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the Chief Class

#region Using Directive
using System;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
#endregion

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Represents a Chief who oversees multiple villages.
    /// </summary>
    
    /// <remarks>
    /// <see cref="IDNumber"/> is uniquely indexed <b>over serving chiefs only</b> - see
    /// <c>ApplicationDbContext</c>. Filtered rather than plain, for the same reason as the
    /// councillor's: the service has always refused a duplicate ID number and nothing
    /// enforced it, but a chief who has left office must not block a later record for the
    /// same person.
    /// </remarks>
    [Table("Chief", Schema = "MasterData")]
    public class Chief : IEntity, IPerson
	{
        /// <summary>
        /// Gets or sets the Title of the Chief.
        /// </summary>
        public eTitle Title { get; set; }

        /// <summary>
        /// Gets or sets the LastName of the Chief.
        /// </summary>
        /// <summary>
        /// Gets or sets the chief's given name.
        /// </summary>
        /// <remarks>
        /// Added because Chief was the only person record with no given-name field: it
        /// overloaded IEntity.Name, which is the record label every other entity uses for
        /// a display title. Headsman and Councillor both already had FullName.
        /// </remarks>
        [MaxLength(100)]
        public string FullName { get; set; }

        [MaxLength(100)]
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the IDNumber of the Chief.
        /// </summary>
        [MaxLength(32)]
        public string IDNumber { get; set; }

        /// <summary>
        /// Gets or sets the Gender of the Chief.
        /// </summary>
        public eGender Gender { get; set; }

        /// <summary>
        /// Represents the date when the chief was formally installed.
        /// </summary>
        public DateTime InstalledDate { get; set; }

        /// <summary>
        /// Indicates whether the chief is officially recognized by the government.
        /// </summary>
        public bool IsGovernmentRecognized { get; set; }

        /// <summary>
        /// The date on which the chief received government recognition, if applicable.
        /// </summary>
        public DateTime? RecognitionDate { get; set; }

        /// <summary>
        /// The name of the clan to which the chief belongs.
        /// </summary>
        [MaxLength(100)]
        public string ClanName { get; set; }

        /// <summary>
        /// The lineage or ancestral line associated with the chief.
        /// </summary>
        [MaxLength(500)]
        public string Lineage { get; set; }

        /// <summary>
        /// Gets or sets the chief's contact telephone number. Optional.
        /// </summary>
        /// <remarks>
        /// Requirement 4. A chief had <b>no contact information at all</b> - no number, no
        /// address. Held inline, as the councillor's is, rather than through the `Contact`
        /// entity: one person, one number, and a join buys nothing here.
        /// </remarks>
        [MaxLength(30)]
        public string? ContactNumber { get; set; }

        /// <summary>
        /// Gets or sets the chief's email address. Optional.
        /// </summary>
        [MaxLength(256)]
        public string? Email { get; set; }

        /// <summary>
        /// Gets or sets the reference of the instrument that recognised the chief - a
        /// proclamation, gazette or departmental notice. Optional.
        /// </summary>
        /// <remarks>
        /// Requirement 13. <see cref="RecognitionDate"/> recorded when recognition happened
        /// and nothing recorded what it was. The same field, under the same name, is on
        /// <see cref="TraditionalCouncil"/>.
        /// </remarks>
        [MaxLength(128)]
        public string? RecognitionReference { get; set; }

        /// <summary>
        /// Gets or sets the authority that recognised the chief - the provincial department,
        /// the premier's office, a royal house. Optional.
        /// </summary>
        /// <remarks>Requirement 14.</remarks>
        [MaxLength(150)]
        public string? RecognisedBy { get; set; }

        /// <summary>
        /// The current status of the chief's appointment.
        /// </summary>
        public eAppointmentStatus AppointmentStatus { get; set; }

        /// <summary>
        /// A collection of headmen serving under the chief.
        /// </summary>
        public List<Headsman> Headmen { get; set; } = new();

        /// <summary>
        /// Every recorded change to this chief's standing or official title.
        /// </summary>
        public ICollection<ChiefChange> Changes { get; set; } = new List<ChiefChange>();

        /// <summary>
        /// Gets or sets the Tribe of the Chief.
        /// </summary>
        public eTribes Tribe { get; set; }
        public string Biography { get; set; }

        #region IEntity

        /// <summary>
        /// Gets or sets the unique identifier for the Village.
        /// </summary>
        public Guid Id { get; set; } = Guid.NewGuid();

        /// <summary>
        /// Gets or sets the name of the Village.
        /// </summary>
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
