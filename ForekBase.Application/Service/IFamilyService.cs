// <copyright file="IFamilyService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    05/04/2025 19:523 PM
// Purpose:         Defines the IFamilyService interface

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Family;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service
{
    public interface IFamilyService
    {
        Task<ValidationResponse> DeleteFamilyAsync(Guid familyId);
        Task<ValidationResponse> AddFamilyAsync(FamilyViewModel familyViewModel);
        Task<ValidationResponse> UpdateFamilyAsync(FamilyViewModel familyViewModel);
        Task<IEnumerable<FamilyViewModel>> GetAllFamiliesAsync();   
        Task<IEnumerable<FamilyViewModel>> GetFamiliesByVillageIdAsync(Guid villageId);
        Task<FamilyViewModel> GetFamily(Guid familyId);
    }
}
