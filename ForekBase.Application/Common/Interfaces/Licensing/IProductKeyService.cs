using ForekBase.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ForekBase.Application.Common.Interfaces.Licensing
{
    public interface IProductKeyService
    {
        Task<ProductKey?> GetActiveAsync();
        Task<bool> HasValidActiveAsync();
        Task<ProductKey?> FindByKeyAsync(string key);
        Task<(bool Success, string Error, ProductKey? Entity)> ActivateAsync(string key, Guid tenantId, string user);
        Task<ProductKey> GenerateAsync(Guid tenantId, int durationInDays, decimal price, string user);
        Task RevokeAsync(Guid id, string user);
        Task<IEnumerable<ProductKey>> GetTenantKeysAsync(Guid tenantId);
        Task ExpireIfNeededAsync(); // housekeeping
    }
}