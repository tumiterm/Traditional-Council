// <copyright file="ServiceProviderService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    06/Jun/2025 12:29 PM
// Purpose:         Defines the ServiceProviderService.

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Service.Projects;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Projects;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service
{
    /// <summary>
    /// Service responsible for managing service-provider operations.
    /// </summary>
    public class ServiceProviderService : IServiceProviderService
    {
        #region Private Fields
        private readonly IUnitOfWork _context;
        private readonly ILogger<ServiceProviderService> _logger;
        private readonly IMapper _mapper;
        #endregion

        /// <summary>
        /// Initializes a new instance of the <see cref="ServiceProviderService"/> class.
        /// </summary>
        /// <param name="context">The database context.</param>
        /// <param name="logger">The logger instance.</param>
        /// <param name="mapper">The auto mapper instance.</param>
        public ServiceProviderService(IUnitOfWork context, ILogger<ServiceProviderService> logger, IMapper mapper)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _mapper = mapper ?? throw new ArgumentNullException(nameof(mapper));
        }

        /// <summary>
        /// Asynchronously adds a new service provider to the database.
        /// </summary>
        /// <param name="serviceProviderViewModel">The view model containing the service provider details to add.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> AddServiceProviderAsync(ServiceProviderViewModel serviceProviderViewModel)
        {
            if (serviceProviderViewModel == null)
            {
                string errorMessage = string.Format("Input data is null");
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            if (string.IsNullOrWhiteSpace(serviceProviderViewModel.Name))
            {
                string errorMessage = "Service provider name is required";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            var exists = await _context.ServiceProvider.DoesEntityExistAsync<ServiceProviders>(sp => sp.Name == serviceProviderViewModel.Name);

            if (exists)
            {
                string errorMessage = "Service provider with this name already exists";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                Guid key = Guid.NewGuid();

                var serviceProvider = new ServiceProviders()
                {
                    BusinessType = serviceProviderViewModel.BusinessType,
                    ServiceProviderType = serviceProviderViewModel.ServiceProviderType,
                    ContactDetailsId = serviceProviderViewModel.ContactDetailsId,
                    ContactPerson = serviceProviderViewModel.ContactPerson,
                    ContactDetails = new()
                    {
                        Id = Guid.NewGuid(),
                        SecondaryCellphoneNumber = serviceProviderViewModel.SecondaryCellphoneNumber,
                        Email = serviceProviderViewModel.Email,
                        PrimaryCellphoneNumber = serviceProviderViewModel.PrimaryCellphoneNumber,   
                    },
                    Id = key,
                    Name = serviceProviderViewModel.Name,
                    RegistrationNumber = serviceProviderViewModel.RegistrationNumber,
                    YearsOfExperience = serviceProviderViewModel.YearsOfExperience,
                    Description = serviceProviderViewModel.Description,
                    OperationalStatus = eServiceProviderOperationStatus.Submitted,
                    AdminRemark = serviceProviderViewModel.AdminRemark,
                    OperatingLicense = serviceProviderViewModel.OperatingLicense,
                };

                var results = await _context.Project.CreateEntityAsync(serviceProvider);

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
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while adding the service provider");
                return new ValidationResponse("An error occurred while adding the service provider");
            }
        }

        /// <summary>
        /// Asynchronously deletes a service provider from the database.
        /// </summary>
        /// <param name="serviceProviderViewModel">The view model containing the service provider details, including the ID of the provider to delete.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> DeleteServiceProviderAsync(ServiceProviderViewModel serviceProviderViewModel)
        {
            if (serviceProviderViewModel == null)
            {
                string errorMessage = string.Format("Input data is null");
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            if (serviceProviderViewModel.Id == Guid.Empty)
            {
                string errorMessage = "Invalid service provider ID";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var serviceProvider = await _context.ServiceProvider.GetEntityAsync<ServiceProviders>(sp => sp.Id == serviceProviderViewModel.Id);

                if (serviceProvider == null)
                {
                    string errorMessage = "Service provider not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                await _context.ServiceProvider.DeleteEntityAsync(serviceProvider);
                var saveResult = await _context.SaveChangesAsync();

                if(!saveResult.IsError)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to delete the service provider";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while deleting the service provider");
                return new ValidationResponse("An error occurred while deleting the service provider");
            }
        }

        /// <summary>
        /// Asynchronously retrieves all service providers from the database.
        /// </summary>
        /// <returns>An <see cref="IEnumerable{ServiceProviderViewModel}"/> containing all service providers, or an empty collection if none are found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<IEnumerable<ServiceProviderViewModel>> GetAllServiceProvidersAsync()
        {
            try
            {
                var serviceProviders = await _context.ServiceProvider.GetAllAsync<ServiceProviders>(includes: "ContactDetails");  
                
                if(serviceProviders == null || !serviceProviders.Any())
                {
                    _logger.LogInformation("No service providers found");
                    return Enumerable.Empty<ServiceProviderViewModel>();
                }

                return _mapper.Map<IEnumerable<ServiceProviderViewModel>>(serviceProviders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving service providers");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously retrieves a service provider by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the service provider to retrieve.</param>
        /// <returns>A <see cref="ServiceProviderViewModel"/> representing the service provider, or null if not found.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the retrieval process.</exception>
        public async Task<ServiceProviderViewModel> GetServiceProviderByIdAsync(Guid id)
        {
            if (id == Guid.Empty)
            {
                string errorMessage = "Invalid service provider ID";
                _logger.LogError(errorMessage);
                return null;
            }

            try
            {
                var serviceProvider = await _context.ServiceProvider.GetEntityAsync<ServiceProviders>(sp => sp.Id == id);
                if (serviceProvider == null)
                {
                    _logger.LogInformation("Service provider not found for ID: {Id}", id);
                    return null;
                }

                return _mapper.Map<ServiceProviderViewModel>(serviceProvider);

            }catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while retrieving the service provider");
                throw;
            }
        }

        /// <summary>
        /// Asynchronously updates an existing service provider in the database.
        /// </summary>
        /// <param name="serviceProviderViewModel">The view model containing the updated service provider details.</param>
        /// <returns>A <see cref="ValidationResponse"/> indicating success or containing an error message if the operation fails.</returns>
        /// <exception cref="Exception">Thrown if an unexpected error occurs during the operation.</exception>
        public async Task<ValidationResponse> UpdateServiceProviderAsync(ServiceProviderViewModel serviceProviderViewModel)
        {
            if (serviceProviderViewModel == null)
            {
                string errorMessage = "Input data is null";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            if (serviceProviderViewModel.Id == Guid.Empty)
            {
                string errorMessage = "Invalid service provider ID";
                _logger.LogError(errorMessage);
                return new ValidationResponse(errorMessage);
            }

            try
            {
                var existingServiceProvider = await _context.ServiceProvider.GetEntityAsync<ServiceProviders>(sp => sp.Id == serviceProviderViewModel.Id);

                if (existingServiceProvider == null)
                {
                    string errorMessage = "Service provider not found";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }

                existingServiceProvider.OperationalStatus = serviceProviderViewModel.OperationalStatus;
                existingServiceProvider.ModifiedBy = "System";
                existingServiceProvider.ModifiedOn = DateTime.UtcNow;  
                
                _mapper.Map(existingServiceProvider,serviceProviderViewModel);
                var provider = await _context.ServiceProvider.UpdateEntityAsync(existingServiceProvider);

                if (provider is not null)
                {
                    return new ValidationResponse();
                }
                else
                {
                    string errorMessage = "Failed to update the service provider";
                    _logger.LogError(errorMessage);
                    return new ValidationResponse(errorMessage);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while updating the service provider");
                return new ValidationResponse("An error occurred while updating the service provider");
            }
        }

        /// <summary>
        /// Asynchronously retrieves a collection of service providers formatted for selection controls.
        /// </summary>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. The task result contains a collection of <see cref="SelectViewModel"/> instances.
        /// </returns>
        public async Task<IEnumerable<SelectViewModel>> GetServiceProvidersForSelectAsync(CancellationToken cancellationToken = default)
        {
            return await _context.ServiceProvider.GetAllByAsync<ServiceProviders, SelectViewModel>(
                  selector: sp => new SelectViewModel
                  {
                      Id = sp.Id,
                      DisplayText = $"({sp.RegistrationNumber}) {sp.Name}"
                  });
        }

    }
}
