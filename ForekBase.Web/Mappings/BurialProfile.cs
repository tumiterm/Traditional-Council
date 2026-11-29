// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the BurialProfile mapping configuration

#region Usings
using AutoMapper;
using ForekBase.Application.Common.Utility;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Enums;
using System;
using ForekBase.Domain.Entities.ViewModels;
using System.Linq;
#endregion

namespace ForekBase.Web.Mappings
{
    /// <summary>
    /// Maps the burial aggregate - cemetery, plot, death report and burial record - onto its
    /// view models.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This replaces four bare <c>ReverseMap()</c> registrations in <c>MappingProfiles</c>.
    /// Each of them mapped every like-named member in both directions, which meant a view
    /// model carried the entity navigations straight back onto a tracked entity, and the
    /// screens had no flat fields to read so the views walked the entity graph themselves.
    /// </para>
    /// <para>
    /// The read direction is flattened. The write direction exists only for the fields a user
    /// may legitimately set: identifiers, audit columns, status and the entity navigations are
    /// all ignored, and the services set them explicitly.
    /// </para>
    /// </remarks>
    public class BurialProfile : Profile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BurialProfile"/> class.
        /// </summary>
        public BurialProfile()
        {
            // ---------------------------------------------------------------- Cemetery ------
            CreateMap<Cemetery, CemeteryViewModel>()
                .ForMember(d => d.VillageName,
                    o => o.MapFrom(s => s.Village != null ? s.Village.Name : null))
                .ForMember(d => d.PlotsCreated,
                    o => o.MapFrom(s => s.BurialSites != null ? s.BurialSites.Count : 0))
                .ForMember(d => d.PlotsAvailable,
                    o => o.MapFrom(s => s.BurialSites != null
                        ? s.BurialSites.Count(b => b.BurialPlotStatus == eBurialPlotStatus.Available)
                        : 0));

            CreateMap<CemeteryViewModel, Cemetery>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.Village, o => o.Ignore())
                .ForMember(d => d.BurialSites, o => o.Ignore())
                .ForMember(d => d.PlotsAllocated, o => o.Ignore())
                .ForMember(d => d.IsActive, o => o.Ignore())
                .ForMember(d => d.CreatedBy, o => o.Ignore())
                .ForMember(d => d.CreatedOn, o => o.Ignore())
                .ForMember(d => d.ModifiedBy, o => o.Ignore())
                .ForMember(d => d.ModifiedOn, o => o.Ignore())
                .ForMember(d => d.Version, o => o.Ignore());

            // -------------------------------------------------------------- Burial site -----
            CreateMap<BurialSite, BurialSiteViewModel>()
                .ForMember(d => d.CemeteryName,
                    o => o.MapFrom(s => s.Cemetery != null ? s.Cemetery.Name : null));

            CreateMap<BurialSiteViewModel, BurialSite>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.Cemetery, o => o.Ignore())
                .ForMember(d => d.BurialRecord, o => o.Ignore())
                .ForMember(d => d.BurialPlotStatus, o => o.Ignore())
                .ForMember(d => d.Name, o => o.Ignore())
                .ForMember(d => d.IsActive, o => o.Ignore())
                .ForMember(d => d.CreatedBy, o => o.Ignore())
                .ForMember(d => d.CreatedOn, o => o.Ignore())
                .ForMember(d => d.ModifiedBy, o => o.Ignore())
                .ForMember(d => d.ModifiedOn, o => o.Ignore())
                .ForMember(d => d.Version, o => o.Ignore());

            // ------------------------------------------------------------- Burial record ----
            CreateMap<BurialRecord, BurialRecordViewModel>();

            // -------------------------------------------------------------- Death report ----
            // The burial details live on the burial record, one row down; the screens show
            // them beside the death, so they are flattened here instead of each view walking
            // the graph for itself.
            CreateMap<DeathReport, DeathReportViewModel>()
                .ForMember(d => d.BurialSiteId,
                    o => o.MapFrom(s => s.BurialRecord != null ? s.BurialRecord.BurialSiteId : null))
                .ForMember(d => d.BurialDate,
                    o => o.MapFrom(s => s.BurialRecord != null ? s.BurialRecord.BurialDate : default))
                .ForMember(d => d.CeremonyDetails,
                    o => o.MapFrom(s => s.BurialRecord != null ? s.BurialRecord.CeremonyDetails : null))
                .ForMember(d => d.BurialType,
                    o => o.MapFrom(s => s.BurialRecord != null ? s.BurialRecord.BurialType : default))
                .ForMember(d => d.ServiceProvidersId,
                    o => o.MapFrom(s => s.BurialRecord != null ? s.BurialRecord.ServiceProvidersId : null))
                .ForMember(d => d.BurialPreference,
                    o => o.MapFrom(s => s.BurialRecord != null ? s.BurialRecord.BurialPreference : default))
                .ForMember(d => d.DeceasedName,
                    o => o.MapFrom(s => s.CommunityMember != null
                        ? PersonValidation.ToDisplayName(s.CommunityMember)
                        : null))
                .ForMember(d => d.IDNumber,
                    o => o.MapFrom(s => s.CommunityMember != null ? s.CommunityMember.IDNumber : null))
                .ForMember(d => d.VillageName,
                    o => o.MapFrom(s => s.CommunityMember != null && s.CommunityMember.Village != null
                        ? s.CommunityMember.Village.Name
                        : null))
                .ForMember(d => d.PlotNumber,
                    o => o.MapFrom(s => s.BurialRecord != null && s.BurialRecord.BurialSite != null
                        ? s.BurialRecord.BurialSite.PlotNumber
                        : null))
                .ForMember(d => d.CemeteryName,
                    o => o.MapFrom(s => s.BurialRecord != null
                        && s.BurialRecord.BurialSite != null
                        && s.BurialRecord.BurialSite.Cemetery != null
                        ? s.BurialRecord.BurialSite.Cemetery.Name
                        : null))
                .ForMember(d => d.YardBurialStatus,
                    o => o.MapFrom(s => s.YardBurialApproval != null && s.YardBurialApproval.IsActive
                        ? (eYardBurialApprovalStatus?)s.YardBurialApproval.ApprovalStatus
                        : null))
                .ForMember(d => d.YardBurialApprovalId,
                    o => o.MapFrom(s => s.YardBurialApproval != null && s.YardBurialApproval.IsActive
                        ? (Guid?)s.YardBurialApproval.Id
                        : null))
                .ForMember(d => d.YardBurialReason,
                    o => o.MapFrom(s => s.YardBurialApproval != null
                        ? s.YardBurialApproval.RequestReason
                        : null))
                .ForMember(d => d.FuneralServiceProvider,
                    o => o.MapFrom(s => s.BurialRecord != null && s.BurialRecord.ServiceProviders != null
                        ? s.BurialRecord.ServiceProviders.Name
                        : null));

            // Write direction: only the death itself. The burial record and the deceased are
            // never written through a mapper - DeathReportService sets the foreign keys by
            // hand so a posted view model cannot reach the change tracker with an entity.
            CreateMap<DeathReportViewModel, DeathReport>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.CommunityMember, o => o.Ignore())
                .ForMember(d => d.BurialRecord, o => o.Ignore())
                .ForMember(d => d.YardBurialApproval, o => o.Ignore())
                .ForMember(d => d.Name, o => o.Ignore())
                .ForMember(d => d.IsActive, o => o.Ignore())
                .ForMember(d => d.CreatedBy, o => o.Ignore())
                .ForMember(d => d.CreatedOn, o => o.Ignore())
                .ForMember(d => d.ModifiedBy, o => o.Ignore())
                .ForMember(d => d.ModifiedOn, o => o.Ignore())
                .ForMember(d => d.Version, o => o.Ignore());
        }
    }
}
