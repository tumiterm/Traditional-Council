// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    13/02/2025 20:24 PM
// Purpose:         Defines the TraditionalCouncilOfficeViewModel Class
#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Council
{
    public record TraditionalCouncilOfficeViewModel
    {
        public string Name { get; set; }
        public Guid Id { get; set; } = Guid.NewGuid();
      //  public Guid TraditionalCouncilId { get; set; }
        public Guid VillageId { get; set; }
        public Guid AddressId { get; set; } = Guid.NewGuid();
        public int PostalCode { get; set; }
        public eProvince Province { get; set; }
        public string StreetLine { get; set; }
        public Guid ContactId { get; set; } = Guid.NewGuid();
        public string PrimaryCellphoneNumber { get; set; }
        public string? SecondaryCellphoneNumber { get; set; }
        public string? Email { get; set; }
    }
}
