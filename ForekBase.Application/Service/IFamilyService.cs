// <copyright file="IFamilyService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    05/04/2025 19:523 PM
// Purpose:         Defines the IFamilyService interface

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service
{
    public interface IFamilyService
    {
        Task<ValidationResponse> DeleteFamilyAsync(Guid familyId);
        Task<ValidationResponse> AddFamilyAsync(Guid familyId, string surname, string identifier, List<CommunityMember> members);
    }
}
