// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/05/2025 13:06 PM
// Purpose:         Defines the Councillor Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    public record CouncillorViewModel
    {
        public eTitle Title { get; set; }
        public string LastName { get; set; }
        public string FullName { get; set; }
        public string IdNumber { get; set; }
        public eGender Gender { get; set; }
        public eSouthAfricanRace Race { get; set; }
        public eCouncillorType CouncillorType { get; set; }
        public string PartyAffiliation { get; set; }
        public string ContactNumber { get; set; }
        public Guid ForcedWardFK { get; set; }
        public string Email { get; set; }
        public Guid MunicipalityId { get; set; }
        public Municipality Municipality { get; set; }
        public DateTime TermStartDate { get; set; }
        public DateTime? TermEndDate { get; set; }
        public eAppointmentStatus AppointmentStatus { get; set; }
    }
}
