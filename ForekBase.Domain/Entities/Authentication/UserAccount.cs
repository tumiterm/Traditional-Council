// <copyright file="UserAccount.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/May/2025 18:46 PM
// Purpose:         Defines the UserAccount class

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Permissions;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
#endregion

namespace ForekBase.Domain.Entities.Authentication
{
    /// <summary>
    /// Represents a user-account entity with personal and authentication details.
    /// </summary>
    [Table("UserAccount", Schema = "Authentication")]
    public partial class UserAccount : IEntity
    {
        /// <summary>
        /// Gets or sets the unique identifier for the user.
        /// </summary>
        [Key]
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the full name of the user.
        /// </summary>
        [Display(Name = "Full Name")]
        [MaxLength(25)]
        [MinLength(3)]
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the last name of the user.
        /// </summary>
        [Display(Name = "Last Name")]
        [MaxLength(25)]
        [MinLength(3)]
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the email address of the user, used as the username.
        /// </summary>
        [DataType(DataType.EmailAddress)]
        [Display(Name = "Email Address")]
        public string? Username { get; set; }

        /// <summary>
        /// Gets or sets the password for the user.
        /// </summary>
        [DataType(DataType.Password)]
        public string Password { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the user's email is verified.
        /// </summary>
        public bool IsEmailVerified { get; set; }

        /// <summary>
        /// Gets or sets the activation code for account verification.
        /// </summary>
        public Guid? ActivationCode { get; set; }

        /// <summary>
        /// Gets or sets the reset password code for password recovery.
        /// </summary>
        public string? ResetPasswordCode { get; set; }

        /// <summary>
        /// Gets or sets the last login date of the user.
        /// </summary>
        [Display(Name = "Last Login Date")]
        public DateTime? LastLoginDate { get; set; }
        public eRole Role { get; set; }
        public ICollection<UserRole> UserRoles { get; set; }
        public Guid? TenantId { get; set; }
        public Tenant? Tenant { get; set; }
        public bool IsActive { get; set; } = true; // used to count licensed seats

        /// <summary>
        /// Gets or sets the traditional council this account is confined to, or
        /// <see langword="null"/> when the account is not confined to one.
        /// </summary>
        /// <remarks>
        /// Phase H. The tenant above is a licensing concept and holds many councils, so it
        /// could never answer whose council a user belongs to - and nothing else recorded it,
        /// which is why every screen took the council from the query string and trusted it.
        /// Null means the account is not confined to one council, which is what an
        /// administrator is; a value confines that account's reads and writes to that council.
        /// </remarks>
        [Display(Name = "Traditional Council")]
        public Guid? TraditionalCouncilId { get; set; }

        #region IEntity

        /// <summary>
        /// The username or identifier of the user who created the village record.
        /// </summary>
        public string CreatedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was created.
        /// </summary>
        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// The username or identifier of the user who last modified the village record.
        /// </summary>
        public string ModifiedBy { get; set; } = "System";

        /// <summary>
        /// The date and time when the village record was last modified.
        /// </summary>

        public DateTime ModifiedOn { get; set; } = DateTime.UtcNow;

        /// <summary>
        /// Indicates whether the village record is currently active.
        /// </summary>
        
        /// <summary>
        /// The version identifier for tracking changes or updates to the village record.
        /// </summary>
        public string Version { get; set; } = "1.0.0";
        #endregion

    }
}
