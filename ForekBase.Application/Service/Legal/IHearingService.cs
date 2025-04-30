using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels.Legal;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Application.Service.Legal
{
    public interface IHearingService
    {
        Task<ValidationResponse> AddHearingAsync(HearingViewModel hearingViewModel);
    }
}
