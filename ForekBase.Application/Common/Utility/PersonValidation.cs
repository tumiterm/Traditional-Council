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

            var titleCheck = Enum.IsDefined(typeof(eTitle), person.Title)
                ? new ValidationResponse()
                : new ValidationResponse("A valid title must be selected.");

            if (titleCheck.IsError)
            {
                return titleCheck;
            }

            return ValidateNames(person.FullName, person.LastName, person.IDNumber, isForeignNational, requireIdNumber);
        }

        /// <summary>
        /// Validates person name and identity fields directly, for records that hold them
        /// without implementing <see cref="IPerson"/>.
        /// </summary>
        /// <param name="givenName">The person's given name.</param>
        /// <param name="surname">The person's surname.</param>
        /// <param name="idNumber">The ID or passport number, if captured.</param>
        /// <param name="isForeignNational">When true, the South African structural check is skipped.</param>
        /// <param name="requireIdNumber">Whether an ID number must be present.</param>
        /// <returns>A failed response describing the first problem found, or a successful one.</returns>
        /// <remarks>
        /// <c>Beneficiary</c> is a person record but has no title, so it cannot implement
        /// <see cref="IPerson"/> without inventing one. It uses this overload instead, which
        /// means a beneficiary is finally held to the same ID rules as everyone else: it
        /// previously checked only that the value matched 13 digits, with no check digit, and
        /// had no way to capture a passport at all.
        /// </remarks>
        public static ValidationResponse ValidateNames(
            string givenName,
            string surname,
            string idNumber,
            bool isForeignNational = false,
            bool requireIdNumber = true)
        {
            var person = new FieldPerson
            {
                FullName = givenName,
                LastName = surname,
                IDNumber = idNumber,
            };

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

            // Title is validated by the IPerson overload before it delegates here;
            // FieldPerson supplies a valid default for callers that have no title.
            var normalizedId = person.IDNumber?.Trim();

            if (string.IsNullOrWhiteSpace(normalizedId))
            {
                return requireIdNumber
                    ? new ValidationResponse("ID or passport number is required.")
                    : new ValidationResponse();
            }

            if (normalizedId.Length > MaxIdNumberLength)
            {
                return new ValidationResponse($"ID or passport number cannot be longer than {MaxIdNumberLength} characters.");
            }

            // A South African ID is 13 digits with a Luhn check digit. A passport has no
            // such structure, so it is only checked for presence and length.
            if (!isForeignNational && !ValidationHelper.IsValidRsaIdentityNumber(normalizedId))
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

        /// <summary>Carries loose person fields through the shared checks.</summary>
        private sealed class FieldPerson : IPerson
        {
            /// <inheritdoc />
            public eTitle Title { get; set; } = eTitle.Mr;

            /// <inheritdoc />
            public string FullName { get; set; }

            /// <inheritdoc />
            public string LastName { get; set; }

            /// <inheritdoc />
            public string IDNumber { get; set; }
        }

        /// <summary>Trims a value, returning null when nothing is left.</summary>
        private static string Clean(string value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
