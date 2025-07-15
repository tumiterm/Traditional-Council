// <copyright file="UserAccountMetaData.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/May/2025 18:46 PM
// Purpose:         Defines the UserAccountMetaData class


using System.ComponentModel.DataAnnotations;

namespace ForekBase.Domain.Entities
{
    /// <summary>
    /// Contains metadata for the <see cref="UserAccountMetaData"/> class, defining validation attributes.
    /// </summary>
    public class UserAccountMetaData
    {
        /// <summary>
        /// Gets or sets the last name of the user.
        /// </summary>
        [Display(Name = "Last Name")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Last name required")]
        public string LastName { get; set; }

        /// <summary>
        /// Gets or sets the email address of the user.
        /// </summary>
        [Display(Name = "Email")]
        [Required(AllowEmptyStrings = false, ErrorMessage = "Email ID required")]
        [DataType(DataType.EmailAddress)]
        public string Email { get; set; }

        /// <summary>
        /// Gets or sets the password of the user.
        /// </summary>
        [Required(AllowEmptyStrings = false, ErrorMessage = "Password is required")]
        [DataType(DataType.Password)]
        [MinLength(6, ErrorMessage = "Minimum 6 characters required")]
        public string Password { get; set; }

        /// <summary>
        /// Gets or sets the confirmation password, ensuring it matches the original password.
        /// </summary>
        [Display(Name = "Confirm Password")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Confirm password and password do not match!")]
        public string ConfirmPassword { get; set; }
    }
}
