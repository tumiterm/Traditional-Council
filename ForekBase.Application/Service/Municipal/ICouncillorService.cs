// <copyright file="ICouncillorService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    30/05/2025 15:16 PM
// Purpose:         Defines the ICouncillorService

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Municipal
{
    public interface ICouncillorService
    {
        Task<ValidationResponse> AddCouncillorAsync(CouncillorViewModel councillorViewModel);
        Task<CouncillorViewModel> GetCouncillorByIdAsync(Guid id);
        Task<IEnumerable<CouncillorViewModel>> GetAllCouncillorsAsync();
    }
}
