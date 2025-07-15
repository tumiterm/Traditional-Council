// <copyright file="ValidationHelper.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    27/04/2025 19:35 PM
// Purpose:         Defines the ValidationHelper 

#region Usings
using System.Text.RegularExpressions;
using ForekBase.Domain.Entities.Common;
using System;
using System.Globalization;
using System.Linq;
using System.ComponentModel.DataAnnotations;
using System.Reflection;
#endregion

namespace ForekBase.Application.Common.Utility
{
    /// <summary>
    /// Defines the ValidationHelper class
    /// The Validation Helper class contains methods which simplify and provide consistenxy
    /// accross common validation tasks
    /// </summary>
    public static class ValidationHelper
    {
        private static string ToSentenceCase(this string value)
        {
            if (value.Length < 1)
            {
                return value;
            }

            return value.Substring(0, 1).ToUpper(CultureInfo.CurrentCulture) + value.Substring(1, value.Length - 1).ToLower(CultureInfo.CurrentCulture);
        }
        public static bool IsValidOrEmptyNumber(string number, int maximumLength)
        {
            if (IsValidOrEmptyNumber(number))
            {
                return (string.IsNullOrWhiteSpace(number) ? string.Empty : number).Length <= maximumLength;
            }

            return false;
        }
        public static bool IsValidModulus10(string number)
        {
            if(!IsValidNumber(number)) 
            { 
                return false;
            }

            int num = 0;
            int num2 = 0;
            for(int i = 0; i< number.Length; i++)
            {
                num2 = Convert.ToInt32(number.Substring(i, 1), CultureInfo.CurrentCulture);
                num2 = (((i + 1) % 2 == 0) ? (num2 * 2) : num2);
                num2 = ((num2 > 9) ? (num2 - 9) : num2);
                num += num2;
            }

            return num % 10 == 0;
        }
        public static bool IsValidOrEmptyNumber(string number)
        {
            if (!Regex.IsMatch(string.IsNullOrWhiteSpace(number) ? string.Empty : number, "^[0-9]+$"))
            {
                return string.IsNullOrEmpty(number);
            }

            return true;
        }
        public static bool IsValidString(string value, string validationPattern)
        {
            return Regex.IsMatch(string.IsNullOrWhiteSpace(value) ? string.Empty : value, validationPattern);
        }
        public static bool IsValidRsaTelephoneNumber(string telephoneNumber)
        {
            return Regex.IsMatch(string.IsNullOrWhiteSpace(telephoneNumber) ? string.Empty : telephoneNumber, "[0](\\d{9})|([0](\\d{2})( |-)((\\d{3}))( |-)(\\d{4}))|[0](\\d{2})( |-)(\\d{7})");
        }
        public static bool IsValidRsaPostalCode(string postalCode)
        {
            if (Regex.IsMatch(string.IsNullOrWhiteSpace(postalCode) ? string.Empty : postalCode, "^([0-9]){4}$"))
            {
                return !Regex.IsMatch(string.IsNullOrWhiteSpace(postalCode) ? string.Empty : postalCode, "^[0]{4}$");
            }

            return false;
        }
        public static bool IsValidRsaMobileNumber(string mobileNumber)
        {
            return Regex.IsMatch(string.IsNullOrWhiteSpace(mobileNumber) ? string.Empty : mobileNumber, "(^0[87][234678]((\\d{7})|( |-)((\\d{3}))( |-)(\\d{4})|( |-)(\\d{7})))");
        }
        public static bool IsValidRsaIdentityNumber(string identityNumber)
        {
            if (identityNumber.Length == 13 && IsValidModulus10(identityNumber) && Regex.IsMatch(string.IsNullOrWhiteSpace(identityNumber) ? string.Empty : identityNumber, "(((\\d{2}((0[13578]|1[02])(0[1-9]|[12]\\d|3[01])|(0[13456789]|1[012])(0[1-9]|[12]\\d|30)|02(0[1-9]|1\\d|2[0-8])))|([02468][048]|[13579][26])0229))(( |-)(\\d{4})( |-)(\\d{3})|(\\d{7}))"))
            {
                return true;
            }

            return false;
        }
        public static bool IsValidRsaContactNumber(string contactNumber)
        {
            if (!string.IsNullOrWhiteSpace(contactNumber) && contactNumber.Trim().Length > 10)
            {
                return false;
            }

            bool flag = IsValidRsaMobileNumber(contactNumber);
            if (!flag)
            {
                flag = IsValidRsaTelephoneNumber(contactNumber);
            }

            return flag;
        }
        public static bool IsValidPhoneNumber(string phoneNumber)
        {
            return Regex.IsMatch(string.IsNullOrWhiteSpace(phoneNumber) ? string.Empty : phoneNumber, "^[0-9]{10}$");
        }
        public static bool IsValidPercent(decimal minimumValidValue, decimal maximumValidValue, string percent)
        {
            if (IsValidCurrency(percent, CultureInfo.CurrentCulture))
            {
                decimal num = Convert.ToDecimal(percent, CultureInfo.CurrentCulture);
                if (num >= minimumValidValue && num <= maximumValidValue)
                {
                    return true;
                }
            }

            return false;
        }
        public static bool IsValidNumber(string number)
        {
            return Regex.IsMatch(string.IsNullOrWhiteSpace(number) ? string.Empty : number, "^[0-9]+$");
        }
        public static bool IsValidEmailAddress(string emailAddress)
        {
            return Regex.IsMatch(string.IsNullOrWhiteSpace(emailAddress) ? string.Empty : emailAddress, "\\b[\\w]+[\\w.-][\\w]+@[\\w]+[\\w.-]\\.[\\w]{2,4}\\b");
        }
        public static bool IsValidCurrency(string value, CultureInfo cultureInfo)
        {
            decimal result;
            return decimal.TryParse(value, NumberStyles.Any, cultureInfo, out result);
        }
        public static void SetValidationResponseError(int errorCode, string errorDescription, string message, string messageTitle, ValidationResponse validationResponse)
        {
            if (validationResponse == null)
            {
                throw new ArgumentNullException("validationResponse");
            }

            validationResponse.ErrorCode = errorCode;
            validationResponse.ErrorDescription = errorDescription;
            validationResponse.IsError = true;
            validationResponse.Message = message;
            validationResponse.MessageTitle = messageTitle;
        }
        public static string DisplayValidationResponse(ValidationResponse validationResponse)
        {
            string text = string.Empty;
            if (!string.IsNullOrEmpty(validationResponse.Message))
            {
                text = text + validationResponse.Message + Environment.NewLine;
            }

            if (!string.IsNullOrEmpty(validationResponse.ErrorDescription) && validationResponse.ErrorDescription != validationResponse.Message)
            {
                text = text + validationResponse.ErrorDescription + Environment.NewLine;
            }

            string text2 = ((validationResponse.Errors.Count > 1) ? "•  " : string.Empty);
            foreach (ValidationError error in validationResponse.Errors)
            {
                if (validationResponse.ErrorDescription != error.Message)
                {
                    text = text + Environment.NewLine + text2 + error.Message;
                }
            }

            return text;
        }
        /// <summary>
        /// Calculates the current age of a person based on their South African ID number.
        /// If the person is not South African, returns 0.
        /// </summary>
        /// <param name="isSouthAfrican">Indicates whether the person is South African.</param>
        /// <param name="idNumber">The 13-digit South African ID number.</param>
        /// <returns>Returns the calculated age if South African; otherwise, returns 0.</returns>
        /// <exception cref="ArgumentException">Thrown if the ID number is not valid.</exception>
        public static int CalculateAge(bool isSouthAfrican, string idNumber)
        {
            if (!isSouthAfrican)
            {
                return 0;
            }

            if (string.IsNullOrWhiteSpace(idNumber) || idNumber.Length != 13 || !idNumber.All(char.IsDigit))
            {
                throw new ArgumentException("Invalid South African ID number. It must be exactly 13 numeric digits.");
            }

            string birthDatePart = idNumber.Substring(0, 6);
            if (!DateTime.TryParseExact(birthDatePart, "yyMMdd", null, System.Globalization.DateTimeStyles.None, out DateTime birthDate))
            {
                throw new ArgumentException("Could not parse birth date from ID number.");
            }

            if (birthDate > DateTime.Today)
            {
                birthDate = birthDate.AddYears(-100);
            }

            var today = DateTime.Today;
            int age = today.Year - birthDate.Year;
            if (birthDate > today.AddYears(-age)) age--;

            return age;
        }

        /// <summary>
        /// Retrieves the display name associated with an enum value, using the DisplayAttribute.
        /// If no display name is set, returns the enum's name.
        /// </summary>
        /// <param name="enumValue">The enum value.</param>
        /// <returns>The display name if available; otherwise, the enum name.</returns>
        /// <exception cref="ArgumentNullException">Thrown when the enumValue is null.</exception>
        public static string GetEnumDisplayName(Enum enumValue)
        {
            if (enumValue == null)
                throw new ArgumentNullException(nameof(enumValue));

            var enumType = enumValue.GetType();
            var memberInfo = enumType.GetMember(enumValue.ToString());

            if (memberInfo.Length > 0)
            {
                var displayAttribute = memberInfo[0].GetCustomAttribute<DisplayAttribute>();
                if (displayAttribute != null)
                {
                    return displayAttribute.GetName();
                }
            }

            return enumValue.ToString();
        }

    }
}
