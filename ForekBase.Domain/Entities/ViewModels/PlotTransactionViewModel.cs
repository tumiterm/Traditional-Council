// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    24/Jul/2025 01:06 AM
// Purpose:         Defines the PlotTransactionViewModel Class

#region Usings
using ForekBase.Domain.Entities.Enums;
using System;
#endregion

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Defines the Transaction ViewModel
    /// </summary>
    public record PlotTransactionViewModel
    {
        /// <summary>
        /// Defines the Primary Key
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// The plot involved in the transaction.
        /// </summary>
        public Guid PlotId { get; set; }
        public Plot Plot { get; set; }

        /// <summary>
        /// Type of transaction (Assignment, Sale, Dispute, Inheritance).
        /// </summary>
        public ePlotTransactionType Type { get; set; }

        /// <summary>
        /// Date the transaction occurred.
        /// </summary>
        public DateTime TransactionDate { get; set; }

        /// <summary>
        /// From owner (if applicable), used for transfer or sale.
        /// </summary>
        public Guid? FromOwnerId { get; set; }
        public CommunityMember? FromOwner { get; set; }

        /// <summary>
        /// To owner (new assignee, buyer, etc.)
        /// </summary>
        public Guid? ToOwnerId { get; set; }
        public CommunityMember? ToOwner { get; set; }

        /// <summary>
        /// Optional sale amount if this was a purchase.
        /// </summary>
        public decimal? Amount { get; set; }

        /// <summary>
        /// Notes or reason for the transaction.
        /// </summary>
        public string? Notes { get; set; }
    }
}
