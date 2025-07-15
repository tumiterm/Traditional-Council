// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 03:39 AM
// Purpose:         Defines the HeadsmenViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.TraditionalLeaders
{
    public record HeadsmenViewModel
    {
        public Guid Id { get; set; }
        public eTitle Title { get; set; }
        public string FullName { get; set; }
        public string LastName { get; set; }
        public DateTime AppointedDate { get; set; }
        public eAppointmentStatus AppointmentStatus { get; set; }
        public List<Entities.Village> Villages { get; set; }
        public Guid ChiefId { get; set; }
        public Chief Chief { get; set; }
    }
}
