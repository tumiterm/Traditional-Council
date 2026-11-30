// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the ValidationResponse Class

#region Usings

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

#endregion

namespace ForekBase.Domain.Entities.Common
{
    /// <summary>
    /// Represents a standardized response for validation operations, including error details and status indicators.
    /// </summary>
    public sealed class ValidationResponse
    {
        /// <summary>
        /// Gets or sets the numeric code representing the specific error, if any.
        /// Default value is 0 for no error.
        /// </summary>
        public int ErrorCode { get; set; }

        /// <summary>
        /// Gets or sets a textual description of the error encountered.
        /// </summary>
        public string ErrorDescription { get; set; }

        /// <summary>
        /// Gets or sets a collection of detailed validation errors.
        /// </summary>
        public ICollection<ValidationError> Errors { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the validation was successful.
        /// </summary>
        public bool IsSuccess { get; set; }

        /// <summary>
        /// Gets or sets a value indicating whether the response represents an error.
        /// </summary>
        public bool IsError { get; set; }

        /// <summary>
        /// Gets or sets a general message associated with the validation response.
        /// </summary>
        /// <remarks>
        /// Falls back to <see cref="ErrorDescription"/> when nothing has been assigned.
        /// <para>
        /// The single-argument constructor fills <see cref="ErrorDescription"/> and leaves
        /// this null, and every service in the application builds its refusals that way -
        /// while eighteen controller actions do <c>TempData["error"] = response.Message</c>.
        /// The notification partial only shows an alert when the value is not null, so every
        /// one of those refusals was invisible: the operation was correctly declined and the
        /// clerk was told nothing whatsoever. Fixed here rather than at the call sites so it
        /// is fixed once, and so a service that does set an explicit message still wins.
        /// </para>
        /// </remarks>
        public string Message
        {
            get => _message ?? ErrorDescription;
            set => _message = value;
        }

        /// <summary>Backing field for <see cref="Message"/>.</summary>
        private string _message;

        /// <summary>
        /// Gets or sets the title for the message, useful for user-facing displays.
        /// </summary>
        public string MessageTitle { get; set; }

        /// <summary>
        /// Gets or sets a return code, typically used for identifying specific response statuses.
        /// </summary>
        public string ReturnCode { get; set; }


        /// <summary>
        /// Initializes a new instance of the <see cref="ValidationResponse"/> class
        /// with default values indicating no error.
        /// </summary>
        public ValidationResponse()
        {
            ErrorCode = 0;
            Errors = new Collection<ValidationError>();
            IsError = false;
        }


        /// <summary>
        /// Initializes a new instance of the <see cref="ValidationResponse"/> class
        /// with a specified error description and marks the response as an error.
        /// </summary>
        /// <param name="errorDescription">A description of the error encountered.</param>
        public ValidationResponse(string errorDescription) : this()
        {
            ErrorDescription = errorDescription;
            IsError = true;
        }

    }
}
