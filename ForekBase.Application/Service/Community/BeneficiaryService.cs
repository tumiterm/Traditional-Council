// <copyright file="BeneficiaryService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    21/04/2025 18:11 PM
// Purpose:         Defines the BeneficiaryService Service

#region Usings
using AutoMapper;
using ForekBase.Application.Common.GuardClauses;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Finance;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Finance;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Community
{
    /// <summary>
    /// Service responsible for managing Beneficiary operations.
    /// </summary>
    public class BeneficiaryService : IBeneficiaryService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<Beneficiary> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="BeneficiaryService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public BeneficiaryService(IUnitOfWork context, ILogger<Beneficiary> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously adds a new beneficiary to the database.
        /// </summary>
        /// <param name="beneficiaryViewModel">The view model containing the beneficiary details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddBeneficiaryAsync(BeneficiaryViewModel beneficiaryViewModel)
        {
            Guard.AgainstNull(beneficiaryViewModel, nameof(beneficiaryViewModel));

            var exists = await _context.Beneficiary.DoesEntityExistAsync<Beneficiary>(b => b.IdNumber == beneficiaryViewModel.IdNumber);

            if (exists)
            {
                const string errorMessage = "This beneficiary is already registered and existing.";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var beneficiary = _mapper.Map<Beneficiary>(beneficiaryViewModel);

                var results = await _context.Beneficiary.CreateEntityAsync(beneficiary);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the beneficiary";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the beneficiary.");
                return new ValidationResponse("An unexpected error occurred while processing the request.");
            }
        }

        /// <summary>
        /// Asynchronously retrieves a beneficiary by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the beneficiary to retrieve.</param>
        /// <returns>A <see cref="BeneficiaryViewModel"/> representing the beneficiary, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<BeneficiaryViewModel> GetBeneficiaryByIdAsync(Guid id)
        {
            Guard.AgainstEmptyGuid(id, nameof(id));

            try
            {
                var beneficiary = await _context.Beneficiary.GetEntityAsync<Beneficiary>(b => b.Id == id);

                Guard.AgainstNull(beneficiary, nameof(beneficiary));

                return _mapper.Map<BeneficiaryViewModel>(beneficiary);

            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the beneficiary");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing beneficiary in the database.
        /// </summary>
        /// <param name="beneficiaryViewModel">The view model containing the updated beneficiary details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateBeneficiaryAsync(BeneficiaryViewModel beneficiaryViewModel)
        {
            Guard.AgainstNull(beneficiaryViewModel, nameof(beneficiaryViewModel));

            Guard.AgainstEmptyGuid(beneficiaryViewModel.Id, nameof(beneficiaryViewModel.Id));

            try
            {
                var existingBeneficiary = await _context.Beneficiary.GetEntityAsync<Beneficiary>(b => b.Id == b.Id);

                Guard.AgainstNull(beneficiaryViewModel, nameof(existingBeneficiary));

                _mapper.Map(beneficiaryViewModel, existingBeneficiary);
                await _context.Beneficiary.UpdateEntityAsync(existingBeneficiary);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the Beneficiary ";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the Beneficiary ");
                return new ValidationResponse("An error occurred while updating the Beneficiary ");
            }
        }
    }
}
