// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    06/Jul/2025 20:11 PM
// Purpose:         Defines the ManageSelectViewModel.

#region Usings
using ForekBase.Domain.Entities.ViewModels.Trading;
using Microsoft.AspNetCore.Mvc.Rendering;
#endregion

namespace ForekBase.Web.ViewModels
{
    /// <summary>
    /// ViewModel used to pass dropdown data to the Manage view.
    /// </summary>
    public class ManageSelectViewModel
    {
        /// <summary>
        /// Gets or sets the collection of wards to be used in selection controls.
        /// </summary>
        public IEnumerable<SelectListItem> Wards { get; set; }

        /// <summary>
        /// Gets or sets the collection of community members to be used in selection controls.
        /// </summary>
        public IEnumerable<SelectListItem> CommunityMembers { get; set; }

        /// <summary>
        /// Gets or sets the collection of service providers to be used in selection controls.
        /// </summary>
        public IEnumerable<SelectListItem> ServiceProviders { get; set; }

        /// <summary>
        /// Gets or sets the collection of  municipalities to be used in selection controls.
        /// </summary>
        public IEnumerable<SelectListItem> Municipalities { get; set; }

        /// <summary>
        /// Gets or sets the collection of  headsmen to be used in selection controls.
        /// </summary>
        public IEnumerable<SelectListItem> Headsmen { get; set; }

        /// <summary>
        /// Gets or sets the collection of  traditionalCouncil to be used in selection controls.
        /// </summary>
        public IEnumerable<SelectListItem> TraditionalCouncil { get; set; }

        /// <summary>
        /// Gets or sets the kinds of ceremony this council holds, for the event form.
        /// </summary>
        /// <remarks>
        /// This was an enum rendered with <c>Html.GetEnumSelectList</c>, which is why a council
        /// could not add a ceremony it holds or take one it does not out of the list.
        /// </remarks>
        public IEnumerable<SelectListItem> CeremonyTypes { get; set; }

        /// <summary>
        /// Gets or sets the collection of  village to be used in selection controls.
        /// </summary>
        public IEnumerable<SelectListItem> Village { get; set; }

        /// <summary>
        /// Gets or sets the collection of  village plots to be used in selection controls.
        /// </summary>
        public IEnumerable<SelectListItem> Plot { get; set; }
        public SpazaHawkerViewModel SpazaHawkerViewModel { get; set; }

    }
}
