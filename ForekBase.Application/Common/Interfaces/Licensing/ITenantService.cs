using ForekBase.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ForekBase.Application.Common.Interfaces.Licensing
{
    public interface ITenantService
    {
        Task<Tenant> CreateAsync(string name, string contactEmail, string user);
        Task<Tenant?> GetAsync(Guid id);
        Task<Tenant?> GetByNameAsync(string name);
        Task<IEnumerable<Tenant>> GetAllAsync();
        Task ActivateAsync(Guid id, string user);
        Task SuspendAsync(Guid id, string user);
    }
}