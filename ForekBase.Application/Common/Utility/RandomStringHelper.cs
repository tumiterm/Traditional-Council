// <copyright file="RandomStringHelper.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    13/Jul/2025 05:01 AM
// Purpose:         Defines the RandomStringHelper.

#region Usings
using System;
using System.Security.Cryptography;
#endregion

namespace ForekBase.Application.Common.Utility
{
    /// <summary>
    /// Generates a random alpha-numeric string
    /// </summary>
    public static class RandomStringHelper
    {
        /// <summary>
        /// Generates a cryptographically secure random string containing only letters (A-Z, a-z).
        /// </summary>
        /// <param name="length">The desired length of the string.</param>
        /// <returns>A randomly generated string of the specified length.</returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when the length is less than or equal to zero.</exception>
        public static string GetRandomString(int length)
        {
            if (length <= 0)
                throw new ArgumentOutOfRangeException(nameof(length), "Length must be greater than 0.");

            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";
            char[] result = new char[length];
            byte[] randomBytes = new byte[length];

            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }

            for (int i = 0; i < length; i++)
            {
                int index = randomBytes[i] % chars.Length;
                result[i] = chars[index];
            }

            return new string(result);
        }
    }
}
