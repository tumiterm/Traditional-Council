// <copyright file="DisputeService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    29/04/2025 16:41 PM
// Purpose:         Defines the DisputeService class

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Fam;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Family;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Legal
{
    public class DisputeService : IDisputeService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<DisputeService> _logger;
        private readonly IMapper _mapper;
        #endregion

        public DisputeService(IUnitOfWork context, ILogger<DisputeService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
        }
        public async Task<ValidationResponse> LodgeDisputeAsync(DisputeViewModel disputeViewModel)
        {
            if(disputeViewModel == null)
            {
                return new ValidationResponse("Error: dispute cannot be empty or null");
            }

            var exists = await _context.Dispute.DoesEntityExistAsync<Dispute>(f => f.Name == disputeViewModel.Name);

            if(exists)
            {
                return new ValidationResponse("Error: Case already exists...");
            }

            Dispute dispute = new()
            {
                CommunityMemberId = disputeViewModel.CommunityMemberId,
                DateSummoned = disputeViewModel.DateSummoned,
                DisciplinaryAction = disputeViewModel.DisciplinaryAction,
                HearingDate = disputeViewModel.HearingDate,
                OffenseDescription = disputeViewModel.OffenseDescription,
                Name = disputeViewModel.Name,
                Notes = disputeViewModel.Notes,
                Verdict = disputeViewModel.Verdict,
                Id = Guid.NewGuid(),
                CreatedBy = "System",
                CreatedOn = DateTime.UtcNow,
                IsActive = true,
                ModifiedBy = "System",
                ModifiedOn = DateTime.UtcNow,   
                Version = "1.0.0"
            };

            var results = await _context.Dispute.CreateEntityAsync(dispute);  

            if(results == null)
            {
                return new ValidationResponse("Error: Model error");
            }
            
            var validationRes = await _context.SaveChangesAsync();

            return new ValidationResponse();

        }

        public async Task<IEnumerable<DisputeViewModel>> GetDisputesAsync()
        {
            var disputes = await _context.Dispute.GetAllAsync<Dispute>();

            if(disputes == null || !disputes.Any())
            {
                return Enumerable.Empty<DisputeViewModel>();
            }

            return _mapper.Map<IEnumerable<DisputeViewModel>>(disputes);
        }


        public Task<ValidationResponse> UpdateDisputeAsync(DisputeViewModel disputeViewModel)
        {
            throw new NotImplementedException();
        }
    }
}
