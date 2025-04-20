// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    20/04/2025 20:04 PM
// Purpose:         Defines the TraditionalCouncilViewModel

using System;

namespace ForekBase.Domain.Entities.ViewModels.TradCouncil
{
    public record TraditionalCouncilViewModel
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public Guid VillageId { get; set; }
    }
}
