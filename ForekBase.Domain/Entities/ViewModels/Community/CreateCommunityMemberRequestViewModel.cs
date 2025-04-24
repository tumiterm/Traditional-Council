// <copyright file="IVillage.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/04/2025 17:59 PM
// Purpose:         Defines the CreateCommunityMemberRequestViewModel

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Community
{
    public class CreateCommunityMemberRequestViewModel
    {
        public eTitle Title { get; set; }
        public string FullName { get; set; }
        public string LastName { get; set; }
        public eGender Gender { get; set; }
        public bool IsForeigner { get; set; }
        public DateTime DateOfBirth { get; set; }
        public Guid ContactDetailsId { get; set; }
        public Guid AddressId { get; set; }
        public Guid FamilyId { get; set; }
        public Guid? SpouseId { get; set; }
        public string IDNumber { get; set; }
    }
}
