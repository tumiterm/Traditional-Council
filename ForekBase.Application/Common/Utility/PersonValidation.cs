// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the PersonValidation helper

#region Usings
using ForekBase.Domain.Entities.Common;
using ForekBase.Domain.Entities.Enums;
using System;
using System.Linq;
#endregion

namespace ForekBase.Application.Common.Utility
{
    /// <summary>
    /// One place to validate and format the people the system records, whoever they are.
    /// </summary>
    /// <remarks>
    /// The RSA ID check and the name rules were previously written out again for each kind
    /// of person, or — more often — simply left out. <c>CommunityMember</c> registration
    /// gained a real ID check; <c>Chief</c> registration validated nothing at all, despite
    /// holding an ID number. This shares the rules rather than restating them.
    /// </remarks>
    public static class PersonValidation
    {
        /// <summary>Maximum length of a given name or surname.</summary>
        public const int MaxNameLength = 100;

        /// <summary>Maximum length of an ID or passport number.</summary>
        public const int MaxIdNumberLength = 32;

        /// <summary>
        /// Validates the person fields common to every person record.
        /// </summary>
        /// <param name="person">The person to validate.</param>
        /// <param name="isForeignNational">
        /// When true, the ID number is treated as a passport number and the South African
        /// structural check is skipped.
        /// </param>
        /// <param name="requireIdNumber">
        /// Whether an ID number must be present. Some records (a headman, for instance) do
        /// not capture one.
        /// </param>
        /// <returns>A failed response describing the first problem found, or a successful one.</returns>
        public static ValidationResponse Validate(
            IPerson person,
            bool isForeignNational = false,
            bool requireIdNumber = true)
        {
            if (person == null)
            {
                return new ValidationResponse("No person details were supplied.");
            }

            if (string.IsNullOrWhiteSpace(person.FullName))
            {
                return new ValidationResponse("First name is required.");
            }

            if (person.FullName.Trim().Length > MaxNameLength)
            {
                return new ValidationResponse($"First name cannot be longer than {MaxNameLength} characters.");
            }

            if (string.IsNullOrWhiteSpace(person.LastName))
            {
                return new ValidationResponse("Surname is required.");
            }

            if (person.LastName.Trim().Length > MaxNameLength)
            {
                return new ValidationResponse($"Surname cannot be longer than {MaxNameLength} characters.");
            }

            if (!Enum.IsDefined(typeof(eTitle), person.Title))
            {
                return new ValidationResponse("A valid title must be selected.");
            }

            var idNumber = person.IDNumber?.Trim();

            if (string.IsNullOrWhiteSpace(idNumber))
            {
                return requireIdNumber
                    ? new ValidationResponse("ID or passport number is required.")
                    : new ValidationResponse();
            }

            if (idNumber.Length > MaxIdNumberLength)
            {
                return new ValidationResponse($"ID or passport number cannot be longer than {MaxIdNumberLength} characters.");
            }

            // A South African ID is 13 digits with a Luhn check digit. A passport has no
            // such structure, so it is only checked for presence and length.
            if (!isForeignNational && !ValidationHelper.IsValidRsaIdentityNumber(idNumber))
            {
                return new ValidationResponse(
                    "That is not a valid South African ID number. Capture a passport number instead if the person is a foreign national.");
            }

            return new ValidationResponse();
        }

        /// <summary>
        /// Formats a person for display as "Title Given Surname", omitting anything missing.
        /// </summary>
        /// <param name="person">The person to format.</param>
        /// <returns>The display name, or an empty string if nothing is set.</returns>
        /// <remarks>
        /// Several screens built this by hand and got it wrong in different ways — one
        /// rendered the surname twice, another interpolated the title enum inside a database
        /// projection so it came out as its underlying integer.
        /// </remarks>
        public static string ToDisplayName(IPerson person)
        {
            if (person == null)
            {
                return string.Empty;
            }

            var parts = new[]
            {
                ValidationHelper.GetEnumDisplayName(person.Title),
                person.FullName?.Trim(),
                person.LastName?.Trim(),
            };

            return string.Join(" ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
        }

        /// <summary>
        /// Normalizes the person's text fields in place: trims them and drops empties to null.
        /// </summary>
        /// <param name="person">The person to normalize.</param>
        public static void Normalize(IPerson person)
        {
            if (person == null)
            {
                return;
            }

            person.FullName = Clean(person.FullName);
            person.LastName = Clean(person.LastName);
            person.IDNumber = Clean(person.IDNumber);
        }

        /// <summary>Trims a value, returning null when nothing is left.</summary>
        private static string Clean(string value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
