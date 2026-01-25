// <copyright file="TenantService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/05/2023 20:53 PM
// Purpose:         Defines the TenantService class

#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Licensing
{
    /// <summary>
    /// Provides operations for creating, retrieving, and managing tenants within the application.
    /// </summary>
    /// <remarks>The TenantService coordinates tenant-related actions such as creation, retrieval, activation,
    /// and suspension. It relies on an underlying unit of work for data persistence and logging for audit purposes.
    /// This service is typically used by application components that require tenant management functionality.</remarks>
    public class TenantService : ITenantService
    {
        #region Fields
        private readonly IUnitOfWork _uow;
        private readonly ILogger<TenantService> _logger;
        #endregion

        /// <summary>
        /// Initializes a new instance of the TenantService class with the specified unit of work and logger.
        /// </summary>
        /// <param name="uow">The unit of work instance used to manage data persistence and transactions for tenant operations. Cannot be
        /// null.</param>
        /// <param name="logger">The logger used to record diagnostic and operational information for the TenantService. Cannot be null.</param>
        public TenantService(IUnitOfWork uow, ILogger<TenantService> logger)
        {
            _uow = uow;
            _logger = logger;
        }

        /// <summary>
        /// Asynchronously creates a new tenant with the specified name and contact email.
        /// </summary>
        /// <param name="name">The name of the tenant to create. Cannot be null, empty, or consist only of white-space characters. Must be
        /// unique.</param>
        /// <param name="contactEmail">The contact email address for the tenant. Can be null or empty if no contact email is provided.</param>
        /// <param name="user">The identifier of the user creating the tenant. Used to set audit information.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the newly created tenant.</returns>
        /// <exception cref="ArgumentException">Thrown if the name parameter is null, empty, or consists only of white-space characters.</exception>
        /// <exception cref="InvalidOperationException">Thrown if a tenant with the specified name already exists.</exception>
        public async Task<Tenant> CreateAsync(string name, string contactEmail, string user)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Tenant name required.", nameof(name));

            var existing = await GetByNameAsync(name);
            if (existing != null)
                throw new InvalidOperationException("Tenant name already exists.");

            var tenant = new Tenant
            {
                Name = name.Trim(),
                ContactEmail = contactEmail?.Trim(),
                CreatedBy = user,
                ModifiedBy = user,
            };

            await _uow.Tenant.CreateEntityAsync(tenant);
            await _uow.SaveChangesAsync();
            _logger.LogInformation("Created tenant {TenantName}", name);
            return tenant;
        }

        /// <summary>
        /// Asynchronously retrieves a tenant by its unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the tenant to retrieve.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the tenant with the specified
        /// identifier, or <see langword="null"/> if no matching tenant is found.</returns>
        public async Task<Tenant?> GetAsync(Guid id) => await _uow.Tenant.GetEntityAsync<Tenant>(t => t.Id == id);

        /// <summary>
        /// Asynchronously retrieves a tenant by its unique name.
        /// </summary>
        /// <param name="name">The unique name of the tenant to retrieve. Cannot be null.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the tenant with the specified
        /// name, or null if no such tenant exists.</returns>
        public async Task<Tenant?> GetByNameAsync(string name)
        {
            var set = await _uow.Tenant.GetEntityAsync<Tenant>(t => t.Name == name);
            return set;
        }

        /// <summary>
        /// Asynchronously retrieves all tenants from the data store.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result contains an enumerable collection of all
        /// tenants. The collection will be empty if no tenants are found.</returns>
        public async Task<IEnumerable<Tenant>> GetAllAsync()
        {
            return await _uow.Tenant.GetAllAsync<Tenant>();
        }

        /// <summary>
        /// Activates the tenant with the specified identifier asynchronously.
        /// </summary>
        /// <remarks>If the tenant with the specified identifier does not exist, the method completes
        /// without making any changes.</remarks>
        /// <param name="id">The unique identifier of the tenant to activate.</param>
        /// <param name="user">The name of the user performing the activation. This value is recorded as the modifier of the tenant.</param>
        /// <returns>A task that represents the asynchronous activation operation.</returns>
        public async Task ActivateAsync(Guid id, string user)
        {
            var tenant = await GetAsync(id);
            if (tenant == null) return;
            tenant.Status = eTenantStatus.Active;
            tenant.ModifiedBy = user;
            tenant.ModifiedOn = DateTime.UtcNow;
            await _uow.SaveChangesAsync();
        }

        /// <summary>
        /// Suspends the tenant with the specified identifier asynchronously.
        /// </summary>
        /// <remarks>If the tenant with the specified identifier does not exist, the method completes
        /// without making any changes.</remarks>
        /// <param name="id">The unique identifier of the tenant to suspend.</param>
        /// <param name="user">The name of the user performing the suspension. This value is recorded as the modifier of the tenant.</param>
        /// <returns>A task that represents the asynchronous suspend operation.</returns>
        public async Task SuspendAsync(Guid id, string user)
        {
            var tenant = await GetAsync(id);
            if (tenant == null) return;
            tenant.Status = eTenantStatus.Suspended;
            tenant.ModifiedBy = user;
            tenant.ModifiedOn = DateTime.UtcNow;
            await _uow.SaveChangesAsync();
        }
    }
}