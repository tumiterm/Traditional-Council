// <copyright file="TradingService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    04/Jul/2025 00:39 AM
// Purpose:         Defines the TradingService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Trading;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Trading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Trading
{
    /// <summary>
    /// Service responsible for managing trading-related operations.
    /// </summary>
    public class TradingService : ITradingService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<TradingService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="TradingService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public TradingService(IUnitOfWork context, ILogger<TradingService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Adds a new Spaza Hawker entry based on the provided view model.
        /// </summary>
        /// <param name="spazaHawkerViewModel">The view model containing data to create the entity.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating the result of the operation.</returns>
        public async Task<ValidationResponse> AddSpazaHawkerAsync(SpazaHawkerViewModel spazaHawkerViewModel)
        {
            try
            {
                var validationResult = ValidateSpazaHawkerViewModel(spazaHawkerViewModel);

                if (validationResult.IsError)
                {
                    _logger.LogInformation("Validation failed: {Errors}", string.Join(", ", validationResult.Errors));
                    return validationResult;
                }

                var exists = await DoesSpazaHawkerExistAsync(spazaHawkerViewModel.Code);

                if (exists)
                {
                    var errorMessage = "Trading Service provider with this code already exists";
                    _logger.LogInformation(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                var spazaHawker = MapToEntity(spazaHawkerViewModel);

                var results = await _context.SpazaHawker.CreateEntityAsync(spazaHawker);

                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to save the service provider";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error while adding SpazaHawker with code {Code}", spazaHawkerViewModel.Code);
                return new ValidationResponse("Unable to save due to a database issue. Please try again later.");
            }
            catch (Exception ex)
            {
                const string errorMessage = "An unexpected error occurred while adding the trading service provider.";
                _logger.LogError(ex, errorMessage);
                return new ValidationResponse(errorMessage);
            }
        }

        /// <summary>
        /// Asynchronously deletes a trading service-provider from the database.
        /// </summary>
        /// <param name="spazaHawkerViewModel">The view model containing the trading details, including the ID of the trader to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteSpazaHawkerAsync(SpazaHawkerViewModel spazaHawkerViewModel)
        {
            var validationResult = ValidateSpazaHawkerViewModel(spazaHawkerViewModel);

            if (validationResult.IsError)
            {
                _logger.LogInformation("Validation failed: {Errors}", string.Join(", ", validationResult.Errors));
                return validationResult;
            }
            try
            {
                var spazaHawker = await _context.SpazaHawker.GetEntityAsync<SpazaHawker>(sh => sh.Id == spazaHawkerViewModel.Id && sh.Code == spazaHawkerViewModel.Code);

                if (spazaHawker == null)
                {
                    string errorMessage = "trading provider not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.SpazaHawker.DeleteEntityAsync(spazaHawker);
                var saveResult = await _context.SaveChangesAsync();

                if (!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = $"Error occured attempting to delete SpazaHawker with code {spazaHawkerViewModel.Code}";
                    _logger.LogInformation(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Database error while deleting SpazaHawker with code {Code}", spazaHawkerViewModel.Code);
                return new ValidationResponse("Unable to delete due to a database issue. Please try again later.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the trading service provider");
                return new ValidationResponse("An error occurred while deleting the trading service provider");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all trading service providers from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{SpazaHawkerViewModel}"/> containing all trading service providers, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<SpazaHawkerViewModel>> GetAllSpazaHawkersAsync()
        {
            try
            {
                var spazaHawkers = await _context.SpazaHawker.GetAllAsync<SpazaHawker>(includes: "Address,ServiceProvider,Contact,CommunityMember,Ward");

                if (spazaHawkers == null || !spazaHawkers.Any())
                {
                    _logger.LogInformation("No tradingservice providers found");
                    return Enumerable.Empty<SpazaHawkerViewModel>();
                }

                return _mapper.Map<IEnumerable<SpazaHawkerViewModel>>(spazaHawkers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving trading service providers");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a trading service provider by its unique identifier.
        /// </summary>
        /// <param name="Id">The unique identifier of the trading service provider to retrieve.</param>
        /// <returns>A <see cref="SpazaHawkerViewModel"/> representing the trading service provider, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<SpazaHawkerViewModel> GetSpazaHawkerByIdAsync(Guid Id)
        {
            if (Id == Guid.Empty)
            {
                string errorMessage = "Invalid trading service provider ID";
                _logger.LogError(errorMessage);
                return null;
            }

            try
            {
                var spazaHawker = await _context.SpazaHawker.GetEntityAsync<SpazaHawker>(sh => sh.Id == Id);
                if (spazaHawker == null)
                {
                    _logger.LogInformation("Trading service provider not found for ID: {Id}", Id);
                    return null;
                }

                return _mapper.Map<SpazaHawkerViewModel>(spazaHawker);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the trading service provider");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing training service provider in the database.
        /// </summary>
        /// <param name="spazaHawkerViewModel">The view model containing the updated training service provider details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateSpazaHawkerAsync(SpazaHawkerViewModel spazaHawkerViewModel, eServiceProviderOperationStatus Status)
        {
            try
            {
                var spazaHawkerExists = await _context.SpazaHawker.GetEntityAsync<SpazaHawker>(sh => sh.Id == spazaHawkerViewModel.Id);

                if (spazaHawkerExists == null)
                {
                    var errorMessage = "Error: Trading Service provider not found";
                    _logger.LogInformation(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                _mapper.Map(spazaHawkerExists, spazaHawkerViewModel);

                spazaHawkerExists.Status = Status;
                spazaHawkerExists.ModifiedOn = DateTime.UtcNow;
                spazaHawkerExists.ModifiedBy = "System";

                var validationResult = ValidateSpazaHawkerViewModel(spazaHawkerViewModel);

                if (validationResult.IsError)
                {
                    _logger.LogInformation("Validation failed: {Errors}", string.Join(", ", validationResult.Errors));
                    return validationResult;
                }

                var provider = await _context.ServiceProvider.UpdateEntityAsync(spazaHawkerExists);

                if (provider is not null)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the training service provider";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                const string errorMessage = "An error occurred while updating the training service provider";
                _logger.LogError(ex, errorMessage);
                return new ValidationResponse(errorMessage);
            }
        }

        #region Private Methods

        /// <summary>
        /// Maps a <see cref="SpazaHawkerViewModel"/> to a <see cref="SpazaHawker"/> entity,
        /// including related <see cref="Address"/>, <see cref="Contact"/>, and <see cref="BusinessHour"/> objects.
        /// </summary>
        /// <param name="vm">The view model containing data for a Spaza/Hawker entity.</param>
        /// <returns>
        /// A fully populated <see cref="SpazaHawker"/> entity ready for persistence to the database.
        /// </returns>
        private SpazaHawker MapToEntity(SpazaHawkerViewModel vm)
        {
            var contactId = Guid.NewGuid();
            var addressId = Guid.NewGuid();

            return new SpazaHawker
            {
                ServiceProvidersId = vm.ServiceProvidersId,
                CommunityMemberId = vm.CommunityMemberId,
                ShopSize = vm.ShopSize,
                SiteDevelopmentPlan = vm.SiteDevelopmentPlan,
                TradingAreaStreet = vm.TradingAreaStreet,
                TypeOfGoodsServicesTraded = vm.TypeOfGoodsServicesTraded,
                BlockDermacationNumber = vm.BlockDermacationNumber,
                ServiceProvider = vm.ServiceProvider,
                Code = $"Trade-{RandomStringHelper.GetRandomString(4)}",
                CommunityMember = vm.CommunityMember,
                IsRequireParkingAndDropOff = vm.IsRequireParkingAndDropOff,
                Facility = vm.Facility,
                IsNewBusiness = vm.IsNewBusiness,
                NumberOfDaysPerWeek = vm.NumberOfDaysPerWeek,
                NumberOfYearsTrading = vm.NumberOfYearsTrading,
                PermitNumber = vm.PermitNumber,
                WrittenMotivation = vm.WrittenMotivation,
                BusinessHours = vm.BusinessHours.Select(bh => new BusinessHour
                {
                    Day = bh.Day,
                    OpenTime = bh.OpenTime,
                    CloseTime = bh.CloseTime
                }).ToList(),
                AddressId = addressId,
                WardId = vm.WardId,
                Status = eServiceProviderOperationStatus.Submitted,
                StandErfNumber = vm.StandErfNumber,
                BankingConfirmationLetter = vm.BankingConfirmationLetter,
                CIPCDocument = vm.CIPCDocument,
                LeaseAgreementOrDeed = vm.LeaseAgreementOrDeed,
                TaxClearance = vm.TaxClearance,
                Ward = vm.Ward,
                Address = new Address
                {
                    Id = addressId,
                    AddressType = vm.AddressType,
                    StreetLine = vm.StreetLine,
                    city = vm.city,
                    Province = vm.Province,
                    PostalCode = vm.PostalCode
                },
                ContactId = contactId,
                Contact = new Contact
                {
                    Id = contactId,
                    PhoneNumber = vm.PhoneNumber,
                    Email = vm.Email,
                    Name = string.Empty
                }
            };
        }

        /// <summary>
        /// Validates the given <see cref="SpazaHawkerViewModel"/> instance.
        /// </summary>
        /// <param name="viewModel">The view model containing Spaza/Hawker information to validate.</param>
        /// <returns>
        /// A <see cref="ValidationResponse"/> object indicating whether validation passed or failed,
        /// including any validation error messages as a single concatenated string.
        /// </returns>
        private ValidationResponse ValidateSpazaHawkerViewModel(SpazaHawkerViewModel viewModel)
        {
            var errors = new List<string>();

            if (viewModel == null)
            {
                errors.Add("Input data is null");
            }
            else
            {
                if (!IsNumberOfTradeDaysValid(viewModel))
                {
                    errors.Add("Error: Invalid number of trading days supplied!");
                }
                if (viewModel.ServiceProvidersId == Guid.Empty)
                {
                    errors.Add("Invalid trading service provider Id");
                }
            }

            return errors.Any()
                ? new ValidationResponse(string.Join("; ", errors))
                : new ValidationResponse();
        }

        /// <summary>
        /// Asynchronously checks if a Spaza/Hawker entity with the specified code exists in the data context.
        /// </summary>
        /// <param name="code">The unique code identifying the Spaza/Hawker entity.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains 
        /// <c>true</c> if an entity with the specified code exists; otherwise, <c>false</c>.
        /// </returns>
        private async Task<bool> DoesSpazaHawkerExistAsync(string code)
        {
            return await _context.SpazaHawker.DoesEntityExistAsync<SpazaHawker>(sh => sh.Code == code);
        }

        /// <summary>
        /// Validates that the number of trade days per week does not exceed 7.
        /// </summary>
        /// <param name="model">The <see cref="SpazaHawkerViewModel"/> instance to validate.</param>
        /// <returns><c>true</c> if the number of trade days is between 1 and 7 (inclusive); otherwise, <c>false</c>.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the model is null.</exception>
        public static bool IsNumberOfTradeDaysValid(SpazaHawkerViewModel model)
        {
            if (model == null)
                throw new ArgumentNullException(nameof(model));

            return model.NumberOfDaysPerWeek >= 1 && model.NumberOfDaysPerWeek <= 7;
        }
        #endregion

    }
}
