using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ForekBase.Application.Service.Licensing
{
    public class TenantService : ITenantService
    {
        private readonly IUnitOfWork _uow;
        private readonly ILogger<TenantService> _logger;

        public TenantService(IUnitOfWork uow, ILogger<TenantService> logger)
        {
            _uow = uow;
            _logger = logger;
        }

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
                ModifiedBy = user
            };

            await _uow.Tenant.CreateEntityAsync(tenant);
            await _uow.SaveChangesAsync();
            _logger.LogInformation("Created tenant {TenantName}", name);
            return tenant;
        }

        public async Task<Tenant?> GetAsync(Guid id) => await _uow.Tenant.GetEntityAsync<Tenant>(t => t.Id == id);

        public async Task<Tenant?> GetByNameAsync(string name)
        {
            var set = await _uow.Tenant.GetEntityAsync<Tenant>(t => t.Name == name);
            return set;
        }

        public async Task<IEnumerable<Tenant>> GetAllAsync()
        {
            return await _uow.Tenant.GetAllAsync<Tenant>();
        }

        public async Task ActivateAsync(Guid id, string user)
        {
            var tenant = await GetAsync(id);
            if (tenant == null) return;
            tenant.Status = eTenantStatus.Active;
            tenant.ModifiedBy = user;
            tenant.ModifiedOn = DateTime.UtcNow;
            await _uow.SaveChangesAsync();
        }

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