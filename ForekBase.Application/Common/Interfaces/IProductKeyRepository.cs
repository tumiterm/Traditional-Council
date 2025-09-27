// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    27/Sep/2025 12:48 PM
// Purpose:         Defines the IProductKeyRepository Interface

#region Usings
using ForekBase.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Application.Common.Interfaces
{
    /// <summary>
    /// Represents a repository for managing <see cref="ProductKey"/> entities.
    /// Extends the generic <see cref="IRepository{T}"/> interface for additional operations specific to ProductKey.
    /// </summary>
    public interface IProductKeyRepository : IRepository<ProductKey>
    {
        /// <summary>
        /// Updates an existing <see cref="ProductKey"/> entity in the repository.
        /// </summary>
        /// <param name="productKey">
        /// The <see cref="ProductKey"/> entity containing the updated data.
        /// </param>
        Task<ProductKey> Update(ProductKey productKey);
    }
}
