// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    24/07/2025 01:37 AM
// Purpose:         Defines the PlotOccupantAuditTrailViewModel.

namespace ForekBase.Domain.Entities.ViewModels
{
    /// <summary>
    /// Defines the PlotOccupantAuditTrailViewModel
    /// </summary>
    public record PlotOccupantAuditTrailViewModel
    {
        public PlotOccupantViewModel PlotOccupantViewModel { get; set; }
        public PlotHistoryViewModel PlotHistoryViewModel { get; set; }
        public PlotTransactionViewModel PlotTransactionViewModel { get; set; }
        public PlotViewModel PlotViewModel { get; set; }
    }
}
