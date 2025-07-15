// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    29/Jun/2025 21:37 PM
// Purpose:         Defines the MemberLevyPaymentViewModel Class


namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Represents the view model for a member's levy payment, 
    /// including payment details and associated community information.
    /// </summary>
    public record MemberLevyPaymentViewModel
    {
        /// <summary>
        /// Gets or sets the payment details.
        /// </summary>
        public PaymentViewModel Payment { get; set; }

        /// <summary>
        /// Gets or sets the community member levy information.
        /// </summary>
        public CommunityMemberLevyViewModel CML { get; set; }

        /// <summary>
        /// Gets or sets the name of the village associated with the member.
        /// </summary>
        public string VillageName { get; set; }

        /// <summary>
        /// Gets or sets the name of the traditional council responsible for the village.
        /// </summary>
        public string TraditionalCouncilName { get; set; }

        /// <summary>
        /// Gets or sets the phone number of the traditional council.
        /// </summary>
        public string TraditionalCouncilPhoneNumber { get; set; }

        /// <summary>
        /// Gets or sets the email address of the traditional council.
        /// </summary>
        public string TraditionalCouncilEmail { get; set; }
    }

}
