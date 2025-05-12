// <copyright file="IHearingService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    29/04/2025 16:41 PM
// Purpose:         Defines the IHearingService

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Legal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Legal
{
    public interface IHearingService
    {
        Task<ValidationResponse> AddHearingAsync(HearingViewModel hearingViewModel);
    }
}
