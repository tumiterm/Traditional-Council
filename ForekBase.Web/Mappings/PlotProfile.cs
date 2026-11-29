// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the PlotProfile mapping configuration

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels;
using System.Linq;
#endregion

namespace ForekBase.Web.Mappings
{
    /// <summary>
    /// Maps the plot aggregate — plot, occupant, transaction, document and history — onto its
    /// view models.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This replaces five bare <c>ReverseMap()</c> registrations in <c>MappingProfiles</c>. Each
    /// mapped every like-named member in both directions, which is how a posted view model could
    /// carry a whole village, ward, member or child collection onto a tracked entity.
    /// </para>
    /// <para>
    /// The read direction is flattened. The write direction covers only the fields a user may
    /// set: identifiers, audit columns, status and every navigation are ignored, and the
    /// services set them explicitly.
    /// </para>
    /// </remarks>
    public class PlotProfile : Profile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="PlotProfile"/> class.
        /// </summary>
        public PlotProfile()
        {
            // -------------------------------------------------------------------- Plot -------
            CreateMap<Plot, PlotViewModel>()
                .ForMember(d => d.VillageName,
                    o => o.MapFrom(s => s.Village != null ? s.Village.Name : null))
                .ForMember(d => d.WardNumber,
                    o => o.MapFrom(s => s.Ward != null ? (int?)s.Ward.Number : null))
                .ForMember(d => d.AllocatedToName,
                    o => o.MapFrom(s => s.CommunityMember != null
                        ? PersonValidation.ToDisplayName(s.CommunityMember)
                        : null))
                .ForMember(d => d.AllocatedToIdNumber,
                    o => o.MapFrom(s => s.CommunityMember != null ? s.CommunityMember.IDNumber : null))
                .ForMember(d => d.OccupantCount,
                    o => o.MapFrom(s => s.Occupants != null
                        ? s.Occupants.Count(p => p.IsActive)
                        : 0));

            CreateMap<PlotViewModel, Plot>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.PlotNumber, o => o.Ignore())
                .ForMember(d => d.Status, o => o.Ignore())
                .ForMember(d => d.CommunityMemberId, o => o.Ignore())
                .ForMember(d => d.Village, o => o.Ignore())
                .ForMember(d => d.Ward, o => o.Ignore())
                .ForMember(d => d.CommunityMember, o => o.Ignore())
                .ForMember(d => d.Transactions, o => o.Ignore())
                .ForMember(d => d.Documents, o => o.Ignore())
                .ForMember(d => d.History, o => o.Ignore())
                .ForMember(d => d.Occupants, o => o.Ignore())
                .ForMember(d => d.Name, o => o.Ignore())
                .ForMember(d => d.IsActive, o => o.Ignore())
                .ForMember(d => d.CreatedBy, o => o.Ignore())
                .ForMember(d => d.CreatedOn, o => o.Ignore())
                .ForMember(d => d.ModifiedBy, o => o.Ignore())
                .ForMember(d => d.ModifiedOn, o => o.Ignore())
                .ForMember(d => d.Version, o => o.Ignore());

            // ---------------------------------------------------------------- Occupant -------
            // The plot number and the occupant's own details are two navigations away, and the
            // occupant list shows all of them beside the row.
            CreateMap<PlotOccupant, PlotOccupantViewModel>()
                .ForMember(d => d.PlotNumber,
                    o => o.MapFrom(s => s.Plot != null ? s.Plot.PlotNumber : null))
                .ForMember(d => d.OccupantName,
                    o => o.MapFrom(s => s.CommunityMember != null
                        ? PersonValidation.ToDisplayName(s.CommunityMember)
                        : null))
                .ForMember(d => d.IDNumber,
                    o => o.MapFrom(s => s.CommunityMember != null ? s.CommunityMember.IDNumber : null))
                .ForMember(d => d.VillageName,
                    o => o.MapFrom(s => s.Plot != null && s.Plot.Village != null
                        ? s.Plot.Village.Name
                        : null));

            CreateMap<PlotOccupantViewModel, PlotOccupant>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.Plot, o => o.Ignore())
                .ForMember(d => d.CommunityMember, o => o.Ignore())
                .ForMember(d => d.Name, o => o.Ignore())
                .ForMember(d => d.IsActive, o => o.Ignore())
                .ForMember(d => d.CreatedBy, o => o.Ignore())
                .ForMember(d => d.CreatedOn, o => o.Ignore())
                .ForMember(d => d.ModifiedBy, o => o.Ignore())
                .ForMember(d => d.ModifiedOn, o => o.Ignore())
                .ForMember(d => d.Version, o => o.Ignore());

            // ----------------------------------------------- Transaction, document, history --
            // Read only. All three are written by PlotOccupantService, field by field, as part
            // of the same save as the occupant they record.
            CreateMap<PlotTransaction, PlotTransactionViewModel>();
            CreateMap<PlotDocument, PlotDocumentViewModel>();
            CreateMap<PlotHistory, PlotHistoryViewModel>();
        }
    }
}
