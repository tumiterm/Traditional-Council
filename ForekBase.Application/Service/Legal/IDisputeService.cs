

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Legal
{
    public interface IDisputeService
    {
        Task<ValidationResponse> LodgeDisputeAsync(DisputeViewModel disputeViewModel);
        Task<ValidationResponse> UpdateDisputeAsync(DisputeViewModel disputeViewModel);
        Task<IEnumerable<DisputeViewModel>> GetDisputesAsync();
    }
}
