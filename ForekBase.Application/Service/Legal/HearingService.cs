using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Legal;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Application.Service.Legal
{
    public class HearingService : IHearingService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<HearingService> _logger;
        private readonly IMapper _mapper;
        #endregion
        public HearingService(IUnitOfWork context, ILogger<HearingService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
        }
      
        public async Task<ValidationResponse> AddHearingAsync(HearingViewModel hearingViewModel)
        {
            if (hearingViewModel == null)
            {
                return new ValidationResponse("Error: dispute cannot be empty or null");
            }

            var exists = await _context.Hearing.DoesEntityExistAsync<Hearing>(h => h.DisputeId == hearingViewModel.DisputeId);

            if (exists)
            {
                return new ValidationResponse("Error: Hearing already exists...");
            }

            Hearing hearing = new()
            {
                Id = Guid.NewGuid(),
                DisputeId = hearingViewModel.DisputeId,
                Name = "System Hearing",
                HearingDate = hearingViewModel.HearingDate,
                Outcome = hearingViewModel.Outcome,
                CreatedBy = "System",
                CreatedOn = DateTime.UtcNow,
                IsActive = true,
                ModifiedBy = "System",
                ModifiedOn = DateTime.UtcNow,
                Version = "1.0.0"
            };

            var results = await _context.Hearing.CreateEntityAsync(hearing);

            if (results == null)
            {
                return new ValidationResponse("Error: Model error");
            }

            var validationRes = await _context.SaveChangesAsync();

            return new ValidationResponse();
        }
    }
}
