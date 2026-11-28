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
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    [Table("Councillor", Schema = "MasterData")]
    public class Councillor : IEntity, IPerson
    {
        public Guid Id { get; set; }
        public eTitle Title { get; set; }
        public string LastName { get; set; }
        [MaxLength(100)]
        public string FullName { get; set; }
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
        public string PartyAffiliation { get; set; }
        public string ContactNumber { get; set; }
        public string Email { get; set; }
        public Guid MunicipalityId { get; set; } 
        public Municipality Municipality { get; set; } 
        public DateTime TermStartDate { get; set; }
        public DateTime? TermEndDate { get; set; }
        public eAppointmentStatus AppointmentStatus { get; set; }
        public Guid ForcedWardFK { get; set; }

        #region IEntity
        public string CreatedBy { get; set; }
        public DateTime CreatedOn { get; set; }
        public string ModifiedBy { get; set; }
        public DateTime ModifiedOn { get; set; }
        public bool IsActive { get; set; }
        public string Version { get; set; }
        #endregion
    }
}
