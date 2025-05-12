// <copyright file="DisciplinaryActionService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    12/05/2025 01:56 PM
// Purpose:         Defines the DisciplinaryActionService

#region Using
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Legal;
using System;
using System.Collections;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Legal
{
    public class DisciplinaryActionService : IDisciplinaryActionService
    {
        public Task<IEnumerable> GetAllDisciplinaryActionsPerVillage()
        {
            throw new NotImplementedException();
        }

        public Task<DisciplinaryActionViewModel> GetDisciplinaryAction(Guid hearingId)
        {
            throw new NotImplementedException();
        }

        public Task<ValidationResponse> LogDisciplinaryActionAsync(DisciplinaryActionViewModel disciplinaryActionViewModel)
        {
            throw new NotImplementedException();
        }

        public Task<ValidationResponse> UpdateDisciplinaryActionAsync(DisciplinaryActionViewModel disciplinaryActionViewModel)
        {
            throw new NotImplementedException();
        }
    }
}
