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
    /// <summary>
    /// Service implementation for managing disputes, including lodging, updating, and retrieving dispute records.
    /// </summary>
    public class DisputeService : IDisputeService
    {
        #region Private Fields

        private readonly IUnitOfWork _context;
        private readonly ILogger<DisputeService> _logger;
        private readonly IMapper _mapper;

        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="DisputeService"/> class with dependencies.
        /// </summary>
        /// <param name="context">The unit of work for data access operations.</param>
        /// <param name="logger">The logger instance for logging errors or actions.</param>
        /// <param name="mapper">The AutoMapper instance used for object mapping.</param>
        public DisputeService(IUnitOfWork context, ILogger<DisputeService> logger, IMapper mapper)
        {
            _context = context;
            _logger = logger;
            _mapper = mapper;
        }

        /// <summary>
        /// Registers a new dispute in the system.
        /// </summary>
        /// <param name="disputeViewModel">The view model containing dispute details.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating whether the operation was successful or if an error occurred.
        /// </returns>
        public async Task<ValidationResponse> LodgeDisputeAsync(DisputeViewModel disputeViewModel)
        {
            if (disputeViewModel == null)
            {
                return new ValidationResponse("Error: dispute cannot be empty or null");
            }

            var exists = await _context.Dispute.DoesEntityExistAsync<Dispute>(f => f.Name == disputeViewModel.Name);

            if (exists)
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

            if (results == null)
            {
                return new ValidationResponse("Error: Model error");
            }

            var validationRes = await _context.SaveChangesAsync();

            return new ValidationResponse();
        }

        /// <summary>
        /// Retrieves all registered disputes from the system.
        /// </summary>
        /// <returns>
        /// A collection of <see cref="DisputeViewModel"/> objects representing all disputes.
        /// </returns>
        public async Task<IEnumerable<DisputeViewModel>> GetDisputesAsync()
        {
            var disputes = await _context.Dispute.GetAllAsync<Dispute>();

            if (disputes == null || !disputes.Any())
            {
                return Enumerable.Empty<DisputeViewModel>();
            }

            return _mapper.Map<IEnumerable<DisputeViewModel>>(disputes);
        }

        /// <summary>
        /// Updates the details of an existing dispute.
        /// </summary>
        /// <param name="disputeViewModel">The view model containing updated dispute data.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> indicating the success or failure of the update operation.
        /// </returns>
        /// <exception cref="NotImplementedException">Thrown to indicate the method has not been implemented yet.</exception>
        public Task<ValidationResponse> UpdateDisputeAsync(DisputeViewModel disputeViewModel)
        {
            throw new NotImplementedException();
        }
    }
}
