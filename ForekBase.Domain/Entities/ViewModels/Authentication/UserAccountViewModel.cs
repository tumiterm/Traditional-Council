// <copyright file="UserAccountViewModel.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/May/2025 19:42 PM
// Purpose:         Defines the UserAccountViewModel.

#region Usings
using ForekBase.Domain.Entities.Enums;
using ForekBase.Domain.Entities.Permissions;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
#endregion

namespace ForekBase.Domain.Entities.ViewModels.Authentication
{
    /// <summary>
    /// Represents a user-account view-model with personal and authentication details.
    /// </summary>
    public record UserAccountViewModel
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
        public Guid TenantId { get; set; }
        public Tenant Tenant { get; set; }
        public bool IsActive { get; set; } = true; // used to count licensed seats

        /// <summary>
        /// Gets or sets the traditional council this account is confined to, or
        /// <see langword="null"/> when it is not confined to one.
        /// </summary>
        /// <remarks>
        /// Phase H. Carried here so sign-in can mint the <c>councilId</c> claim the query
        /// filters read; see <c>ICouncilContext</c>.
        /// </remarks>
        [Display(Name = "Traditional Council")]
        public Guid? TraditionalCouncilId { get; set; }
    }
}
