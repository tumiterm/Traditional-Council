


#region Usings
using ForekBase.Application.Common.Interfaces;
using ForekBase.Application.Common.Interfaces.Licensing;
using ForekBase.Application.Service.Authentication;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.ViewModels;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Service.Licensing
{
    public class ProductKeyService : IProductKeyService
    {
        #region Fields
        private readonly IUnitOfWork _uow;
        private readonly IMemoryCache _cache;
        private readonly ILogger<ProductKeyService> _logger;
        private const string CacheKey = "ACTIVE_LICENSE_KEY";
        private const string DummyProductKeyValue = "UNLICENSED-PENDING-ACTIVATION";
        #endregion

        public ProductKeyService(IUnitOfWork uow, IMemoryCache cache, ILogger<ProductKeyService> logger)
        {
            _uow = uow;
            _cache = cache;
            _logger = logger;
        }

        public async Task<ProductKey?> GetActiveAsync()
        {
            if (_cache.TryGetValue<ProductKey>(CacheKey, out var pk))
                return pk;

            var all = await _uow.ProductKey.GetAllAsync<ProductKey>(includes: "Tenant");
            var active = all?.FirstOrDefault(k => k.Status == eProductKeyStatus.Active && !k.IsExpired && k.IsActive);
            if (active != null)
            {
                _cache.Set(CacheKey, active, TimeSpan.FromMinutes(10));
            }
            return active;
        }

        public async Task<bool> HasValidActiveAsync() => (await GetActiveAsync())?.IsValid == true;

        public async Task<ProductKey?> FindByKeyAsync(string key)
        {
            key = key.Trim().ToUpperInvariant();
            return (await _uow.ProductKey.GetEntityAsync<ProductKey>(k => k.Key == key));
        }

        public async Task<(bool Success, string Error, ProductKey? Entity)> ActivateAsync(string key, Guid tenantId, string user)
        {
            key = key.Trim().ToUpperInvariant();
            var entity = await FindByKeyAsync(key);
            if (entity == null)
                return (false, "Product key not found.", null);

            if (entity.TenantId != tenantId)
                return (false, "Product key does not belong to the specified tenant.", null);

            if (entity.Status == eProductKeyStatus.Revoked)
                return (false, "Product key has been revoked.", null);

            if (entity.Status == eProductKeyStatus.Active && !entity.IsExpired)
                return (true, "Already active.", entity);

            if (entity.IsExpired)
            {
                entity.Status = eProductKeyStatus.Expired;
                await _uow.SaveChangesAsync();
                return (false, "Product key is expired.", null);
            }

            entity.Status = eProductKeyStatus.Active;
            entity.ActivationDate = DateTime.UtcNow;
            entity.ModifiedBy = user;
            entity.ModifiedOn = DateTime.UtcNow;
            entity.IsActive = true;

            await _uow.SaveChangesAsync();
            _cache.Remove(CacheKey);
            _logger.LogInformation("Product key {Key} activated for tenant {TenantId}", key, tenantId);
            return (true, string.Empty, entity);
        }

        public async Task<ProductKeyActivationResult> ActivateWithResultAsync(string key, Guid tenantId, string user)
        {
            key = key.Trim().ToUpperInvariant();
            var entity = await FindByKeyAsync(key);

            if (entity == null)
                return new(false, null, eProductKeyActivationCode.NotFound, "Product key not found.");

            if (entity.TenantId != tenantId)
                return new(false, null, eProductKeyActivationCode.TenantMismatch, "Product key does not belong to the selected tenant.");

            if (entity.Status == eProductKeyStatus.Revoked)
                return new(false, entity, eProductKeyActivationCode.Revoked, "Product key has been revoked.");

            if (entity.Status == eProductKeyStatus.Active && !entity.IsExpired)
            {
                var expiry = entity.ExpirationDate?.ToString("u") ?? "N/A";
                return new(true, entity, eProductKeyActivationCode.AlreadyActive, $"Product key already active. Expires: {expiry}.");
            }

            if (entity.IsExpired)
            {
                entity.Status = eProductKeyStatus.Expired;
                await _uow.SaveChangesAsync();
                return new(false, entity, eProductKeyActivationCode.Expired, "Product key is expired.");
            }

            // Activate
            entity.Status = eProductKeyStatus.Active;
            entity.ActivationDate = DateTime.UtcNow;
            entity.ModifiedBy = user;
            entity.ModifiedOn = DateTime.UtcNow;
            entity.IsActive = true;

            await _uow.ProductKey.UpdateEntityAsync(entity);
            _cache.Remove(CacheKey);
            _logger.LogInformation("Product key {Key} activated for tenant {TenantId}", key, tenantId);

            var exp = entity.ExpirationDate?.ToString("u") ?? "N/A";
            return new(true, entity, eProductKeyActivationCode.Success, $"Product key activated successfully. Expires: {exp}.");
        }

        public async Task<ProductKey> GenerateAsync(Guid tenantId, int durationInDays, decimal price, string user)
        {
            if (durationInDays <= 0) throw new ArgumentOutOfRangeException(nameof(durationInDays));

            var key = GenerateKey();
            var entity = new ProductKey
            {
                Key = key,
                TenantId = tenantId,
                DurationInDays = durationInDays,
                Price = price,
                CreatedBy = user,
                ModifiedBy = user,
                IsActive = false,
                Name = $"License {DateTime.UtcNow:yyyyMMddHHmmss}"
            };

            await _uow.ProductKey.CreateEntityAsync(entity);
            await _uow.SaveChangesAsync();
            _logger.LogInformation("Generated product key {Key} for tenant {TenantId}", key, tenantId);
            return entity;
        }

        public async Task RevokeAsync(Guid id, string user)
        {
            var entity = await _uow.ProductKey.GetEntityAsync<ProductKey>(pk => pk.Id == id);

            if (entity == null) return;

            entity.Status = eProductKeyStatus.Revoked;
            entity.ModifiedBy = user;
            entity.ModifiedOn = DateTime.UtcNow;

            await _uow.SaveChangesAsync();

            _cache.Remove(CacheKey);
            _logger.LogWarning("Product key {Key} revoked.", entity.Key);
        }

        public async Task<IEnumerable<ProductKey>> GetTenantKeysAsync(Guid tenantId)
        {
            return await _uow.ProductKey.GetAllAsync<ProductKey>(k => k.TenantId == tenantId);
        }

        public async Task ExpireIfNeededAsync()
        {
            var keys = await _uow.ProductKey.GetAllAsync<ProductKey>(k => k.Status == eProductKeyStatus.Active);
            var now = DateTime.UtcNow;
            bool changed = false;
            foreach (var k in keys)
            {
                if (k.IsExpired)
                {
                    k.Status = eProductKeyStatus.Expired;
                    k.ModifiedOn = now;
                    changed = true;
                }
            }
            if (changed)
            {
                await _uow.SaveChangesAsync();
                _cache.Remove(CacheKey);
            }
        }

        public async Task<bool> HasValidActiveAsync(Guid tenantId)
        {
            var key = await GetActiveProductKeyForTenantAsync(tenantId);
            return key is { Status: eProductKeyStatus.Active } && key.ActivationDate.HasValue &&
                   key.ActivationDate.Value.AddDays(key.DurationInDays) > DateTime.UtcNow;
        }

        public async Task<LicenseValidationResult> ValidateTenantLicenseAsync(Guid tenantId, int projectedUserCount = 0)
        {
            var key = await GetActiveProductKeyForTenantAsync(tenantId);
            if (key == null)
                return new(false, "No active license for tenant.", null, 0, 0);

            var expiry = key.ActivationDate?.AddDays(key.DurationInDays);
            if (!expiry.HasValue || expiry <= DateTime.UtcNow || key.Status != eProductKeyStatus.Active)
                return new(false, "License expired or inactive.", key, 0, key.MaxAllowedUsers);

            var users = await _uow.UserAccount.GetAllAsync<Domain.Entities.Authentication.UserAccount>(u => u.TenantId == tenantId && u.IsActive);

            int userCount = users.Where(u => u.TenantId == tenantId && u.IsActive).Count();

            if (userCount + projectedUserCount > key.MaxAllowedUsers)
                return new(false, "Licensed user limit exceeded.", key, userCount, key.MaxAllowedUsers);

            return new(true, null, key, userCount, key.MaxAllowedUsers);
        }

        #region Private Methods
        private async Task<ProductKey?> GetActiveProductKeyForTenantAsync(Guid tenantId)
        {
            var pks = await _uow.ProductKey.GetAllAsync<ProductKey>(pk => pk.TenantId == tenantId && pk.Status == eProductKeyStatus.Active);
            return pks.OrderByDescending(pk => pk.ActivationDate).OrderByDescending(pk => pk.ActivationDate).FirstOrDefault();
        }
        private static string GenerateKey()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            string Segment()
            {
                using var rng = RandomNumberGenerator.Create();

                var bytes = new byte[5];
                var chars = new char[5];
                rng.GetBytes(bytes);

                for (int i = 0; i < 5; i++)
                    chars[i] = alphabet[bytes[i] % alphabet.Length];

                return new string(chars);
            }
            return string.Join('-', Enumerable.Range(0, 5).Select(_ => Segment()));
        }
        #endregion
    }
}
