// <copyright file="MappingProfiles.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    08/04/2025 19:04 PM
// Purpose:         Defines the MappingProfiles

#region Usings
using AutoMapper;
using ForekBase.Domain;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.Authentication;
using ForekBase.Domain.Entities.Events;
using ForekBase.Domain.Entities.Finance;
using ForekBase.Domain.Entities.Trading;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Authentication;
using ForekBase.Domain.Entities.ViewModels.Community;
using ForekBase.Domain.Entities.ViewModels.Events;
using ForekBase.Domain.Entities.ViewModels.Family;
using ForekBase.Domain.Entities.ViewModels.Projects;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
using ForekBase.Domain.Entities.ViewModels.Trading;
using ForekBase.Domain.Entities.ViewModels.Village;
#endregion

namespace ForekBase.Web.Mappings
{
    /// <summary>
    /// Defines AutoMapper configuration for mapping between Village entities and view models.
    /// </summary>
    public class MappingProfiles : Profile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="MappingProfiles"/> class and sets up object mappings.
        /// </summary>
        public MappingProfiles()
        {
            CreateMap<Village, VillageViewModel>();

            CreateMap<CreateVillageViewModel, Village>();

            CreateMap<UpdateVillageViewModel, Village>();

            CreateMap<Family, FamilyViewModel>();

            CreateMap<DisputeViewModel, Dispute>().ReverseMap();

            CreateMap<UserAccountViewModel, UserAccount>().ReverseMap();

            CreateMap<ProjectViewModel, Project>().ReverseMap();

            CreateMap<OpportunityViewModel, Opportunity>().ReverseMap();

            CreateMap<ServiceProviderViewModel, ServiceProviders>().ReverseMap();

            CreateMap<ProjectSubcontractorViewModel, ProjectSubcontractor>().ReverseMap();

            CreateMap<CommunityMemberOpportunityViewModel, CommunityMemberOpportunity>().ReverseMap();

            CreateMap<TraditionalCouncilViewModel, Domain.Entities.TraditionalCouncil>().ReverseMap();

            CreateMap<WardViewModel, Ward>().ReverseMap();

            CreateMap<CemeteryViewModel, Cemetery>().ReverseMap();

            CreateMap<BurialSiteViewModel, BurialSite>().ReverseMap();

            CreateMap<DeathReportViewModel, DeathReport>().ReverseMap();

            CreateMap<BurialRecordViewModel, BurialRecord>().ReverseMap();

            CreateMap<InitiationSchoolViewModel, InitiationSchool>().ReverseMap();

            CreateMap<CircumcisionInitiateViewModel, CircumcisionInitiate>().ReverseMap();

            CreateMap<LevyViewModel, Levy>().ReverseMap();

            CreateMap<PaymentViewModel, Payment>().ReverseMap();

            CreateMap<CommunityMemberLevyViewModel, CommunityMemberLevy>().ReverseMap();

            CreateMap<SpazaHawkerViewModel, SpazaHawker>().ReverseMap();

            CreateMap<CulturalEventViewModel, CulturalEvent>().ReverseMap();

            CreateMap<PlotViewModel, Plot>().ReverseMap();

            CreateMap<PlotDocumentViewModel, PlotDocument>().ReverseMap();

            CreateMap<PlotOccupantViewModel, PlotOccupant>().ReverseMap();

            CreateMap<PlotHistoryViewModel, PlotHistory>().ReverseMap();

            CreateMap<PlotTransactionViewModel, PlotTransaction>().ReverseMap();

            //Fix this mapping
            CreateMap<CommunityMember, CommunityMemberViewModel>()
            .ForMember(dest => dest.PhoneNumber, opt => opt.MapFrom(src => src.ContactDetails.PrimaryCellphoneNumber))
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.ContactDetails.Email))
            .ForMember(dest => dest.StreetLine, opt => opt.MapFrom(src => src.Address.StreetLine))
            .ForMember(dest => dest.City, opt => opt.MapFrom(src => src.Address.city))
            .ForMember(dest => dest.Province, opt => opt.MapFrom(src => src.Address.Province))
            .ForMember(dest => dest.PostalCode, opt => opt.MapFrom(src => src.Address.PostalCode))
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.Spouse != null ? src.Spouse.FullName : null)).ReverseMap();

            CreateMap<CreateCommunityMemberRequestViewModel, CommunityMember>()
            .ForMember(dest => dest.Id, opt => opt.Ignore()) 
            .ForMember(dest => dest.Children, opt => opt.Ignore()) 
            .ForMember(dest => dest.Spouse, opt => opt.Ignore())   
            .ForMember(dest => dest.ContactDetails, opt => opt.Ignore())
            .ForMember(dest => dest.Address, opt => opt.Ignore());
        }
    }

}
