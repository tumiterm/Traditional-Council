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

            // CommunityMember <-> CommunityMemberViewModel now lives in
            // CommunityMemberProfile, which flattens Address, ContactDetails and
            // Qualification. The blanket ReverseMap here could not, which left the view
            // model half-populated in two different ways depending on the lookup used.

            // Chief had no map at all, so _mapper.Map<ChiefViewModel>(chief) threw. It went
            // unnoticed because nothing injected IChiefService. Read direction only: the
            // entity is built field by field in the service.
            CreateMap<Chief, ChiefViewModel>()
                .ForMember(d => d.TribalAuthorityId, o => o.Ignore())
                .ForMember(d => d.TraditionalCouncil, o => o.Ignore());

            // Beneficiary <-> BeneficiaryViewModel now lives in BeneficiaryProfile, which
            // flattens Address and Contact. The blanket ReverseMap here could not: the view
            // model holds them as flat strings while the entity holds child entities, so
            // writing meant string -> Address and reading fell back to ToString().
            //
            // The second registration mapped ICollection<BeneficiaryViewModel> to a single
            // Beneficiary, which is not a meaningful mapping.

        }
    }

}
