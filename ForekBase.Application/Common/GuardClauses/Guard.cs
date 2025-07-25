// <copyright file="ServiceProviderService.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    08/Jun/2025 19:47 PM
// Purpose:         Defines the Guard Clauses.

#region Usings
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
#endregion

namespace ForekBase.Application.Common.GuardClauses
{
    /// <summary>
    /// Provides a set of static methods for common input validations, throwing exceptions when validation fails.
    /// This class is designed to be used in service layers or other parts of the application where input validation is critical.
    /// </summary>
    public static class Guard
    {
        /// <summary>
        /// Ensures that the specified object is not null.
        /// </summary>
        /// <param name="value">The object to check.</param>
        /// <param name="paramName">The name of the parameter being checked.</param>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="value"/> is null.</exception>
        public static void AgainstNull(object value, string paramName)
        {
            if (value == null)
            {
                throw new ArgumentNullException(paramName, "Value cannot be null.");
            }
        }

        /// <summary>
        /// Ensures that the specified string is not null or empty.
        /// </summary>
        /// <param name="value">The string to check.</param>
        /// <param name="paramName">The name of the parameter being checked.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is null or empty.</exception>
        public static void AgainstNullOrEmpty(string value, string paramName)
        {
            if (string.IsNullOrEmpty(value))
            {
                throw new ArgumentException("Value cannot be null or empty.", paramName);
            }
        }

        /// <summary>
        /// Ensures that the specified GUID is not empty.
        /// </summary>
        /// <param name="value">The GUID to check.</param>
        /// <param name="paramName">The name of the parameter being checked.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> is Guid.Empty.</exception>
        public static void AgainstEmptyGuid(Guid value, string paramName)
        {
            if (value == Guid.Empty)
            {
                throw new ArgumentException("GUID cannot be empty.", paramName);
            }
        }

        /// <summary>
        /// Ensures that the specified integer is not negative.
        /// </summary>
        /// <param name="value">The integer to check.</param>
        /// <param name="paramName">The name of the parameter being checked.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="value"/> is negative.</exception>
        public static void AgainstNegative(int value, string paramName)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(paramName, "Value cannot be negative.");
            }
        }

        /// <summary>
        /// Ensures that the specified integer is within the specified range.
        /// </summary>
        /// <param name="value">The integer to check.</param>
        /// <param name="min">The minimum allowed value (inclusive).</param>
        /// <param name="max">The maximum allowed value (inclusive).</param>
        /// <param name="paramName">The name of the parameter being checked.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="value"/> is outside the specified range.</exception>
        public static void AgainstOutOfRange(int value, int min, int max, string paramName)
        {
            if (value < min || value > max)
            {
                throw new ArgumentOutOfRangeException(paramName, $"Value must be between {min} and {max}.");
            }
        }

        /// <summary>
        /// Ensures that the specified string is a valid email address.
        /// </summary>
        /// <param name="email">The email address to check.</param>
        /// <param name="paramName">The name of the parameter being checked.</param>
        /// <exception cref="ArgumentException">Thrown when <paramref name="email"/> is not a valid email address.</exception>
        public static void AgainstInvalidEmail(string email, string paramName)
        {
            if (string.IsNullOrEmpty(email) || !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                throw new ArgumentException("Invalid email address.", paramName);
            }
        }

        /// <summary>
        /// Throws an InvalidOperationException if the specified condition is true.
        /// </summary>
        /// <param name="condition">The condition to evaluate. If true, an exception is thrown.</param>
        /// <param name="message">The message to include in the thrown InvalidOperationException.</param>
        /// <exception cref="InvalidOperationException">Thrown when the condition is true.</exception>
        public static void AgainstInvalidCondition(bool condition, string message)
        {
            if (condition)
                throw new InvalidOperationException(message);
        }

        /// <summary>
        /// Validates that the provided enum value is defined within its enum type.
        /// </summary>
        /// <typeparam name="TEnum">The type of the enum to validate.</typeparam>
        /// <param name="value">The enum value to check.</param>
        /// <param name="paramName">The name of the parameter being validated, used in the exception message.</param>
        /// <exception cref="ArgumentException">Thrown when the enum value is not defined in the specified enum type.</exception>
        public static void AgainstInvalidEnum<TEnum>(TEnum value, string paramName) where TEnum : struct, Enum
        {
            if (!Enum.IsDefined(typeof(TEnum), value))
                throw new ArgumentException($"Invalid value for enum {typeof(TEnum).Name}.", paramName);
        }

        /// <summary>
        /// Checks for duplicate items in a collection based on a key selector function.
        /// </summary>
        /// <typeparam name="T">The type of items in the collection.</typeparam>
        /// <param name="collection">The collection to check for duplicates.</param>
        /// <param name="keySelector">A function to extract the key for each item to compare for duplicates.</param>
        /// <param name="paramName">The name of the parameter being validated, used in the exception message.</param>
        /// <exception cref="ArgumentException">Thrown when duplicate values are found in the collection.</exception>
        public static void AgainstDuplicate<T>(IEnumerable<T> collection, Func<T, object> keySelector, string paramName)
        {
            var duplicates = collection.GroupBy(keySelector).Where(g => g.Count() > 1).ToList();
            if (duplicates.Any())
                throw new ArgumentException($"Duplicate values found in {paramName}.", paramName);
        }
    }
}
