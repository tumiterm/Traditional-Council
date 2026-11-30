// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the GeoValidation helper.

#region Usings
using ForekBase.Domain.Entities.Common;
#endregion

namespace ForekBase.Application.Common.Utility
{
    /// <summary>
    /// Checks that a latitude and longitude are on the earth.
    /// </summary>
    /// <remarks>
    /// Written once because two services need it. <c>PlotService</c> validates beacon
    /// coordinates and <c>VillageService</c> validates a village's position, and a village
    /// accepted any pair of numbers at all - a latitude of 2000 would be stored, rendered on
    /// the map screens and pushed into a Google Maps link.
    /// </remarks>
    public static class GeoValidation
    {
        /// <summary>
        /// Validates a coordinate pair.
        /// </summary>
        /// <param name="latitude">Degrees north, -90 to 90.</param>
        /// <param name="longitude">Degrees east, -180 to 180.</param>
        /// <param name="subject">
        /// What the coordinates belong to, for the message - "A village", "A beacon".
        /// </param>
        /// <returns>
        /// A successful <see cref="ValidationResponse"/>, or one carrying the reason.
        /// </returns>
        public static ValidationResponse Validate(double latitude, double longitude, string subject)
        {
            if (double.IsNaN(latitude) || double.IsInfinity(latitude)
                || double.IsNaN(longitude) || double.IsInfinity(longitude))
            {
                return new ValidationResponse($"{subject} position is not a usable coordinate.");
            }

            if (latitude < -90 || latitude > 90)
            {
                return new ValidationResponse($"{subject} latitude must be between -90 and 90.");
            }

            if (longitude < -180 || longitude > 180)
            {
                return new ValidationResponse($"{subject} longitude must be between -180 and 180.");
            }

            return new ValidationResponse();
        }
    }
}
