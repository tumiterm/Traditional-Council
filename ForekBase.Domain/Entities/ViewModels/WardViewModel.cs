// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    30/05/2025 12:24 PM
// Purpose:         Defines the WardViewModel Class

#region Usings
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    public record WardViewModel
    {
        public Guid Id { get; set; }
        public int Number { get; set; }
        public string Description { get; set; }
        public Guid MunicipalityId { get; set; }
        public Municipality Municipality { get; set; }
    }
}
