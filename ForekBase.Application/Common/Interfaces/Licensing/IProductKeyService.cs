// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    28/Sept/2025 07:54 AM
// Purpose:         Defines the IProductKeyService Interface

#region Usings
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces.Licensing
{
    /// <summary>
    /// Defines operations for managing product keys, including activation, validation,
    /// generation, revocation, and housekeeping.
    /// </summary>
    public interface IProductKeyService
    {
        /// <summary>
        /// Attempts to activate a product key and returns a detailed activation result.
        /// </summary>
        /// <param name="key">The product key string to activate.</param>
        /// <param name="tenantId">The identifier of the tenant requesting activation.</param>
        /// <param name="user">The user performing the activation.</param>
        /// <returns>
        /// A <see cref="ProductKeyActivationResult"/> describing the outcome of the activation.
        /// </returns>
        Task<ProductKeyActivationResult> ActivateWithResultAsync(string key, Guid tenantId, string user);

        /// <summary>
        /// Retrieves the currently active product key, if one exists.
        /// </summary>
        /// <returns>
        /// The active <see cref="ProductKey"/> or <c>null</c> if no active key is found.
        /// </returns>
        Task<ProductKey?> GetActiveAsync();

        /// <summary>
        /// Determines whether there is a valid active product key.
        /// </summary>
        /// <returns><c>true</c> if a valid active key exists; otherwise, <c>false</c>.</returns>
        Task<bool> HasValidActiveAsync();

        /// <summary>
        /// Searches for a product key by its string value.
        /// </summary>
        /// <param name="key">The product key string to search for.</param>
        /// <returns>
        /// The matching <see cref="ProductKey"/> or <c>null</c> if no match is found.
        /// </returns>
        Task<ProductKey?> FindByKeyAsync(string key);

        /// <summary>
        /// Attempts to activate a product key and returns a success flag,
        /// an error message if applicable, and the activated entity if successful.
        /// </summary>
        /// <param name="key">The product key string to activate.</param>
        /// <param name="tenantId">The identifier of the tenant requesting activation.</param>
        /// <param name="user">The user performing the activation.</param>
        /// <returns>
        /// A tuple containing:
        /// <list type="bullet">
        /// <item><c>Success</c> - whether the activation succeeded.</item>
        /// <item><c>Error</c> - a description of the error if activation failed.</item>
        /// <item><c>Entity</c> - the activated <see cref="ProductKey"/> if successful.</item>
        /// </list>
        /// </returns>
        Task<(bool Success, string Error, ProductKey? Entity)> ActivateAsync(string key, Guid tenantId, string user);

        /// <summary>
        /// Generates a new product key for a tenant.
        /// </summary>
        /// <param name="tenantId">The identifier of the tenant for whom the key is generated.</param>
        /// <param name="durationInDays">The duration in days for which the key remains valid.</param>
        /// <param name="price">The price associated with the generated key.</param>
        /// <param name="user">The user generating the key.</param>
        /// <returns>The newly generated <see cref="ProductKey"/>.</returns>
        Task<ProductKey> GenerateAsync(Guid tenantId, int durationInDays, decimal price, string user);

        /// <summary>
        /// Revokes an existing product key.
        /// </summary>
        /// <param name="id">The identifier of the product key to revoke.</param>
        /// <param name="user">The user performing the revocation.</param>
        Task RevokeAsync(Guid id, string user);

        /// <summary>
        /// Retrieves all product keys associated with a tenant.
        /// </summary>
        /// <param name="tenantId">The identifier of the tenant.</param>
        /// <returns>
        /// A collection of <see cref="ProductKey"/> objects belonging to the specified tenant.
        /// </returns>
        Task<IEnumerable<ProductKey>> GetTenantKeysAsync(Guid tenantId);

        /// <summary>
        /// Expires product keys if their validity period has ended.
        /// Intended for background or housekeeping processes.
        /// </summary>
        Task ExpireIfNeededAsync();
        Task<bool> HasValidActiveAsync(Guid tenantId);
        Task<LicenseValidationResult> ValidateTenantLicenseAsync(Guid tenantId, int projectedUserCount = 0);
    }
}