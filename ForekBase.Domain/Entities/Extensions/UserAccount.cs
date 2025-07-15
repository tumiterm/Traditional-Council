// <copyright file="UserAccount.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/May/2025 18:46 PM
// Purpose:         Defines the UserAccount class

#region Usings
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities.Extensions
{
    /// <summary>
    /// Represents a UserAccount entity with metadata annotations.
    /// </summary>
    [MetadataType(typeof(UserAccountMetaData))]
    public partial class UserAccount
    {
        /// <summary>
        /// Gets or sets the confirmation password, used for validation purposes.
        /// </summary>
        public string ConfirmPassword { get; set; }
    }
}
