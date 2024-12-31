// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/12/2024 21:33 PM
// Purpose:         Defines the ValidationError Class

#region Usings
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

#endregion

namespace ForekBase.Domain.Entities.Common
{
    /// <summary>
    /// Represents a validation error, including details such as code, message, and hierarchical context.
    /// </summary>
    public sealed class ValidationError
    {
        /// <summary>
        /// Gets or sets the numeric code representing the specific validation error.
        /// Default value is 0.
        /// </summary>
        public int Code { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier associated with the validation error, if applicable.
        /// </summary>
        public Guid? Id { get; set; }

        /// <summary>
        /// Gets or sets the message describing the validation error.
        /// </summary>
        public string Message { get; set; }

        /// <summary>
        /// Gets or sets the unique identifier of the parent context, if the error is part of a hierarchy.
        /// </summary>
        public Guid? ParentId { get; set; }

        /// <summary>
        /// Gets or sets the hierarchical path of the parent context, providing additional context for the error.
        /// </summary>
        public string ParentPath { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="ValidationError"/> class
        /// with default values, setting the <see cref="Code"/> to 0.
        /// </summary>
        public ValidationError()
        {
            Code = 0;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ValidationError"/> class
        /// with a specified error message.
        /// </summary>
        /// <param name="message">The message describing the validation error.</param>
        public ValidationError(string message)
        {
            Message = message;
        }
    }
}
