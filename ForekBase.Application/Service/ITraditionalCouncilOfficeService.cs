// <copyright file="ITraditionalCouncilOfficeService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    14/04/2025 14:10 PM
// Purpose:         Defines the ITraditionalCouncilOfficeService service


#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Council;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service
{
    public interface ITraditionalCouncilOfficeService
    {
        Task<TraditionalCouncilOfficeViewModel> GetOffice(Guid id);
        Task<IEnumerable<TraditionalCouncilOfficeViewModel>> GetOffices();

        Task<ValidationResponse> CreateOffice(TraditionalCouncilOfficeViewModel model);
        Task<ValidationResponse> UpdateOffice(TraditionalCouncilOfficeViewModel model);
        Task<ValidationResponse> DeleteOffice(Guid id);
    }
}
