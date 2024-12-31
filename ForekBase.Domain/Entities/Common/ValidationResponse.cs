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
        public string Message { get; set; }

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
