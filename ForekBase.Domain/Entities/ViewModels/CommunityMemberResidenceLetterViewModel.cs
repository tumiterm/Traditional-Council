// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    14/Jun/2025 15:22 PM
// Purpose:         Defines the CommunityMemberResidenceLetterViewModel Class

#region Usings
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Defines the Community Member Proof of Residence
    /// </summary>
    public record CommunityMemberResidenceLetterViewModel
    {
        public string AddressLine1 { get; set; }
        public string AddressLine2 { get; set; }
        public string AddressLine3 { get; set;}
        public int PostalCode { get; set; }
        public string Cellphone { get; set; }
        public string Email {get; set;}
        public string MunicipalityName { get; set;}
        public string MunicipalLogo { get; set;}
        public string Ward {  get; set;}
        public string Mayor {  get; set;}
        public string FullName { get; set;}
        public string IDNumber { get; set;}
        public string TraditionalCouncil { get; set;}
        public string VillageName { get; set;}
        public string MunicipalityAddress1 { get; set;}
        public string MunicipalityAddress2 { get; set; }
        public string MunicipalityPostalCode{ get; set; }
        public string MunicipalityTel { get; set; }
        public string MunicipalityMail { get; set; }






    }
}
