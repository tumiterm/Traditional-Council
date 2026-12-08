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

            // Entity to view model only, like the council's. The bare ReverseMap() this
            // replaces was never used in the model-to-entity direction by anything that
            // survives - the add path builds the entity by hand and the update path assigns
            // the editable fields by hand - so the reverse map existed only as a way for a
            // future edit to make the audit columns, the contact foreign key and the
            // opportunities collection writable from a form post.
            CreateMap<ServiceProviders, ServiceProviderViewModel>()
                .ForMember(
                    d => d.PrimaryCellphoneNumber,
                    o => o.MapFrom(s => s.ContactDetails != null ? s.ContactDetails.PrimaryCellphoneNumber : null))
                .ForMember(
                    d => d.SecondaryCellphoneNumber,
                    o => o.MapFrom(s => s.ContactDetails != null ? s.ContactDetails.SecondaryCellphoneNumber : null))
                .ForMember(
                    d => d.Email,
                    o => o.MapFrom(s => s.ContactDetails != null ? s.ContactDetails.Email : null))
                .ForMember(
                    d => d.VillageName,
                    o => o.MapFrom(s => s.Village != null ? s.Village.Name : null))
                .ForMember(
                    d => d.CommunityMemberName,
                    o => o.MapFrom(s => s.CommunityMember != null
                        ? s.CommunityMember.FullName + " " + s.CommunityMember.LastName
                        : null))
                .ForMember(d => d.PermitFile, o => o.Ignore());

            CreateMap<ProjectSubcontractorViewModel, ProjectSubcontractor>().ReverseMap();

            CreateMap<CommunityMemberOpportunityViewModel, CommunityMemberOpportunity>().ReverseMap();

            // One direction only. The bare ReverseMap() this replaces was used by the
            // council's update path (`_mapper.Map(model, entity)`), which made every member
            // of the view model writable onto the entity - status, reference number, audit
            // columns and the chief, municipality, villages, office and council member
            // navigations. The service now assigns the identity fields by hand, so nothing
            // needs a model-to-entity map at all.
            CreateMap<Domain.Entities.TraditionalCouncil, TraditionalCouncilViewModel>()
                .ForMember(d => d.PhoneNumber, o => o.MapFrom(s => s.Contact != null ? s.Contact.PhoneNumber : null))
                .ForMember(d => d.Email, o => o.MapFrom(s => s.Contact != null ? s.Contact.Email : null))
                .ForMember(d => d.LogoFile, o => o.Ignore())
                .ForMember(d => d.PostalCode, o => o.Ignore())
                .ForMember(d => d.StreetLine, o => o.Ignore());

            CreateMap<WardViewModel, Ward>().ReverseMap();

            // Cemetery, BurialSite, DeathReport and BurialRecord are mapped in BurialProfile.
            // Each used to be a bare ReverseMap() here, which mapped the entity navigations in
            // both directions and left the views walking the entity graph for themselves.

            CreateMap<InitiationSchoolViewModel, InitiationSchool>().ReverseMap();

            CreateMap<CircumcisionInitiateViewModel, CircumcisionInitiate>().ReverseMap();

            CreateMap<LevyViewModel, Levy>().ReverseMap();

            CreateMap<PaymentViewModel, Payment>().ReverseMap();

            CreateMap<CommunityMemberLevyViewModel, CommunityMemberLevy>().ReverseMap();

            CreateMap<SpazaHawkerViewModel, SpazaHawker>().ReverseMap();

            CreateMap<CulturalEventViewModel, CulturalEvent>().ReverseMap();

            // Plot, PlotOccupant, PlotTransaction, PlotDocument and PlotHistory are mapped in
            // PlotProfile. Each was a bare ReverseMap() here, which is how a posted view model
            // could carry a whole village, ward, member or child collection onto an entity.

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
