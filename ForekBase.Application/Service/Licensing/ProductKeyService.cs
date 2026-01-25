// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/Sept/2025 07:54 AM
// Purpose:         Defines the ProductKeyService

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
    /// <summary>
    /// Provides services for managing product license keys, including activation, validation, generation, revocation,
    /// and retrieval of product keys for tenants.
    /// </summary>
    /// <remarks>This service coordinates product key operations for multi-tenant applications, supporting
    /// license activation, validation, and enforcement of user limits. It uses caching to optimize retrieval of active
    /// license keys and logs significant license events. All methods are asynchronous and intended for use in
    /// server-side business logic. Thread safety is ensured for concurrent operations. For most scenarios, use this
    /// service to activate or validate product keys, generate new keys for tenants, and enforce licensing
    /// constraints.</remarks>
    public class ProductKeyService : IProductKeyService
    {
        #region Fields
        private readonly IUnitOfWork _uow;
        private readonly IMemoryCache _cache;
        private readonly ILogger<ProductKeyService> _logger;
        private const string CacheKey = "ACTIVE_LICENSE_KEY";
        private const string DummyProductKeyValue = "UNLICENSED-PENDING-ACTIVATION";
        #endregion

        /// <summary>
        /// Initializes a new instance of the ProductKeyService class with the specified unit of work, memory cache, and
        /// logger.
        /// </summary>
        /// <param name="uow">The unit of work used to manage data persistence and transactions.</param>
        /// <param name="cache">The memory cache instance used to store and retrieve cached product key data.</param>
        /// <param name="logger">The logger used to record diagnostic and operational information for the ProductKeyService.</param>
        public ProductKeyService(IUnitOfWork uow, IMemoryCache cache, ILogger<ProductKeyService> logger)
        {
            _uow = uow ?? throw new ArgumentNullException(nameof(uow));
            _cache = cache ?? throw new ArgumentNullException(nameof(cache));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Asynchronously retrieves the currently active product key, if one exists.
        /// </summary>
        /// <remarks>The result is cached for subsequent calls to improve performance. The method returns
        /// only product keys that are active, not expired, and marked as active. If no such product key exists, the
        /// result is null.</remarks>
        /// <returns>A task that represents the asynchronous operation. The task result contains the active product key if found;
        /// otherwise, null.</returns>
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

        /// <summary>
        /// Asynchronously determines whether there is an active item that is valid.
        /// </summary>
        /// <returns>A task that represents the asynchronous operation. The task result is <see langword="true"/> if an active
        /// item exists and is valid; otherwise, <see langword="false"/>.</returns>
        public async Task<bool> HasValidActiveAsync() => (await GetActiveAsync())?.IsValid == true;

        /// <summary>
        /// Asynchronously retrieves a product key that matches the specified key string.
        /// </summary>
        /// <param name="key">The product key string to search for. Leading and trailing whitespace is ignored, and the search is
        /// case-insensitive.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the matching ProductKey if
        /// found; otherwise, null.</returns>
        public async Task<ProductKey?> FindByKeyAsync(string key)
        {
            key = key.Trim().ToUpperInvariant();
            return (await _uow.ProductKey.GetEntityAsync<ProductKey>(k => k.Key == key));
        }

        /// <summary>
        /// Attempts to activate a product key for the specified tenant and user asynchronously.
        /// </summary>
        /// <remarks>The method validates the product key, tenant association, and key status before
        /// attempting activation. If the product key is already active and not expired, the method returns success
        /// without making changes. If the key is expired or revoked, activation fails with an appropriate error
        /// message. The method updates the product key's status and audit fields upon successful activation.</remarks>
        /// <param name="key">The product key to activate. Leading and trailing whitespace is ignored, and the key is compared in a
        /// case-insensitive manner.</param>
        /// <param name="tenantId">The unique identifier of the tenant to which the product key should belong.</param>
        /// <param name="user">The username or identifier of the user performing the activation. Used for audit purposes.</param>
        /// <returns>A tuple containing a boolean indicating whether activation was successful, an error message if activation
        /// failed, and the associated product key entity if activation succeeded; otherwise, null.</returns>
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

        /// <summary>
        /// Attempts to activate a product key for the specified tenant and user, returning a result that indicates the
        /// outcome of the activation attempt.
        /// </summary>
        /// <remarks>The method checks the validity and status of the product key before attempting
        /// activation. If the key is already active, expired, revoked, not found, or does not belong to the specified
        /// tenant, the result will indicate the appropriate status and no activation will occur. On successful
        /// activation, the product key's status and audit fields are updated. This method does not throw exceptions for
        /// common activation failures; instead, all outcomes are represented in the returned result.</remarks>
        /// <param name="key">The product key to activate. Leading and trailing whitespace is ignored, and the key is compared in a
        /// case-insensitive manner. Cannot be null or empty.</param>
        /// <param name="tenantId">The unique identifier of the tenant for which the product key should be activated.</param>
        /// <param name="user">The username or identifier of the user performing the activation. Used for audit purposes.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a <see
        /// cref="ProductKeyActivationResult"/> indicating whether activation was successful, the product key entity (if
        /// found), an activation code describing the result, and a message with additional details.</returns>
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

        /// <summary>
        /// Asynchronously generates a new product key for the specified tenant with the given duration and price.
        /// </summary>
        /// <param name="tenantId">The unique identifier of the tenant for whom the product key is generated.</param>
        /// <param name="durationInDays">The number of days the product key will be valid. Must be greater than zero.</param>
        /// <param name="price">The price associated with the product key.</param>
        /// <param name="user">The username of the individual creating the product key. Used for audit purposes.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the generated product key
        /// entity.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if durationInDays is less than or equal to zero.</exception>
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

        /// <summary>
        /// Revokes the product key with the specified identifier and records the user who performed the revocation.
        /// </summary>
        /// <remarks>If the specified product key does not exist, the method completes without making any
        /// changes. After revocation, the product key's status is updated, the cache is invalidated, and a warning is
        /// logged.</remarks>
        /// <param name="id">The unique identifier of the product key to revoke.</param>
        /// <param name="user">The name of the user performing the revocation. This value is recorded as the modifier of the product key.</param>
        /// <returns>A task that represents the asynchronous revoke operation.</returns>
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

        /// <summary>
        /// Asynchronously retrieves all product keys associated with the specified tenant.
        /// </summary>
        /// <param name="tenantId">The unique identifier of the tenant whose product keys are to be retrieved.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains a collection of product keys
        /// belonging to the specified tenant. The collection is empty if the tenant has no product keys.</returns>
        public async Task<IEnumerable<ProductKey>> GetTenantKeysAsync(Guid tenantId)
        {
            return await _uow.ProductKey.GetAllAsync<ProductKey>(k => k.TenantId == tenantId);
        }

        /// <summary>
        /// Checks all active product keys and updates their status to expired if they have passed their expiration
        /// date.
        /// </summary>
        /// <remarks>If any product keys are marked as expired, the changes are saved to the data store
        /// and the related cache entry is invalidated. This method performs no action if there are no expired
        /// keys.</remarks>
        /// <returns>A task that represents the asynchronous operation.</returns>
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

        /// <summary>
        /// Determines whether the specified tenant has a currently active and valid product key.
        /// </summary>
        /// <param name="tenantId">The unique identifier of the tenant for which to check the active product key status.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains <see langword="true"/> if the
        /// tenant has an active product key that is currently valid; otherwise, <see langword="false"/>.</returns>
        public async Task<bool> HasValidActiveAsync(Guid tenantId)
        {
            var key = await GetActiveProductKeyForTenantAsync(tenantId);
            return key is { Status: eProductKeyStatus.Active } && key.ActivationDate.HasValue &&
                   key.ActivationDate.Value.AddDays(key.DurationInDays) > DateTime.UtcNow;
        }

        /// <summary>
        /// Validates whether the specified tenant's license is active, unexpired, and allows for the current and
        /// projected number of users.
        /// </summary>
        /// <remarks>This method checks for an active and unexpired license for the tenant and ensures
        /// that the sum of current and projected users does not exceed the license's maximum allowed users. If the
        /// license is invalid or the user limit is exceeded, the result contains an appropriate message and details.
        /// The method does not modify any data.</remarks>
        /// <param name="tenantId">The unique identifier of the tenant whose license is to be validated.</param>
        /// <param name="projectedUserCount">The number of additional users to consider when validating the license. Must be zero or greater. Defaults to
        /// 0.</param>
        /// <returns>A LicenseValidationResult indicating whether the tenant's license is valid, including details about the
        /// license status, user counts, and any validation messages.</returns>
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

        /// <summary>
        /// Asynchronously retrieves the most recently activated product key with active status for the specified
        /// tenant.
        /// </summary>
        /// <param name="tenantId">The unique identifier of the tenant whose active product key is to be retrieved.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the most recently activated
        /// active product key for the tenant, or null if no active product key exists.</returns>
        private async Task<ProductKey?> GetActiveProductKeyForTenantAsync(Guid tenantId)
        {
            var pks = await _uow.ProductKey.GetAllAsync<ProductKey>(pk => pk.TenantId == tenantId && pk.Status == eProductKeyStatus.Active);
            return pks.OrderByDescending(pk => pk.ActivationDate).OrderByDescending(pk => pk.ActivationDate).FirstOrDefault();
        }

        /// <summary>
        /// Generates a random, human-friendly key consisting of five segments separated by hyphens.
        /// </summary>
        /// <remarks>The generated key uses only uppercase letters and digits that are less likely to be
        /// confused with one another (for example, the letters 'I' and 'O' and the digit '1' are omitted). This method
        /// is suitable for generating keys for scenarios such as license codes or invitation codes where readability is
        /// important.</remarks>
        /// <returns>A string containing the generated key in the format "AAAAA-AAAAA-AAAAA-AAAAA-AAAAA", where each segment is a
        /// sequence of five uppercase letters or digits, excluding ambiguous characters.</returns>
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
