// <copyright file="StringExtensions.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    31/05/2025 19:56
// Purpose:         Defines the StringExtensions class

using System;

namespace ForekBase.Application.Common.Utility
{
    /// <summary>
    /// Provides extension methods for string manipulation.
    /// </summary>
    public static class StringExtensions
    {
        /// <summary>
        /// Truncates the given string to the specified maximum length and appends an ellipsis ("...") if truncation occurs.
        /// </summary>
        /// <param name="value">The input string to truncate.</param>
        /// <param name="maxLength">The maximum allowed length of the string, including the ellipsis. Default is 30.</param>
        /// <returns>The truncated string with an ellipsis if truncation occurs; otherwise, the original string.</returns>
        /// <exception cref="ArgumentException">Thrown when maxLength is less than 3.</exception>
        public static string TruncateWithEllipsis(this string value, int maxLength = 30)
        {
            if (string.IsNullOrEmpty(value)) return value;
            if (maxLength < 3) throw new ArgumentException("Max lenght too short");

            if (value.Length <= maxLength) return value;

            int charsToKeep = maxLength - 3;
            return $"{value.Substring(0, charsToKeep)}...";
        }

        /// <summary>
        /// Truncates the given string to the specified maximum length, attempting to break at the last space before truncation.
        /// Appends an ellipsis ("...") if no suitable break point is found.
        /// </summary>
        /// <param name="value">The input string to truncate.</param>
        /// <param name="maxLength">The maximum allowed length of the string, including the ellipsis. Default is 30.</param>
        /// <returns>The truncated string, breaking at the last space if possible; otherwise, the truncated string with an ellipsis.</returns>
        /// <exception cref="ArgumentException">Thrown when maxLength is less than 3.</exception>
        public static string TruncateWithEllipsisSmart(this string value, int maxLength = 30)
        {
            if (string.IsNullOrEmpty(value)) return value;
            if (maxLength < 3) throw new ArgumentException("Max lenght too short");

            if (value.Length <= maxLength) return value;

            int lastSpace = value.Substring(0, maxLength - 3).LastIndexOf(' ');

            if (lastSpace <= 0)
            {
                return $"{value.Substring(0, maxLength - 3)}...";
            }

            return $"{value.Substring(0, lastSpace)}...";
        }

        /// <summary>
        /// Gets the display name of the specified enum value using the <see cref="System.ComponentModel.DataAnnotations.DisplayAttribute"/>.
        /// Falls back to the enum value's name if no display attribute is found.
        /// </summary>
        /// <param name="enumValue">The enum value to retrieve the display name for.</param>
        /// <returns>The display name if set; otherwise, the enum value's name.</returns>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="enumValue"/> is null.</exception>
        public static string GetDisplayName(this Enum enumValue)
        {
            return ValidationHelper.GetEnumDisplayName(enumValue);
        }
    }
}

