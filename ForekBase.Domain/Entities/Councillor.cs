// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 13:06 PM
// Purpose:         Defines the Councillor Class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities
{
    [Table("Councillor", Schema = "MasterData")]
    public class Councillor : IEntity
    {
        public Guid Id { get; set; }
        public eTitle Title { get; set; }
        public string LastName { get; set; }
        public string FullName { get; set; }
        public string IdNumber { get; set; }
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
