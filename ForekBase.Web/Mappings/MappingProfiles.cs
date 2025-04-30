// <copyright file="MappingProfiles.cs" company="Forek ICT Services">
//     Copyright © Forek ICT Services.
// </copyright>
// Created By:      Itumeleng Oliphant - (on DESKTOP-72504AI)
// Created Date:    08/04/2025 19:04 PM
// Purpose:         Defines the MappingProfiles

#region Usings
using AutoMapper;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels;
using ForekBase.Domain.Entities.ViewModels.Community;
using ForekBase.Domain.Entities.ViewModels.Family;
using ForekBase.Domain.Entities.ViewModels.TradCouncil;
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
            /// <summary>Maps from <see cref="Village"/> to <see cref="VillageViewModel"/>.</summary>
            CreateMap<Village, VillageViewModel>();

            /// <summary>Maps from <see cref="CreateVillageViewModel"/> to <see cref="Village"/>.</summary>
            CreateMap<CreateVillageViewModel, Village>();

            /// <summary>Maps from <see cref="UpdateVillageViewModel"/> to <see cref="Village"/>.</summary>
            CreateMap<UpdateVillageViewModel, Village>();

            /// <summary>Maps from <see cref="FamilyViewModel"/> to <see cref="Family"/>.</summary>
            CreateMap<Family, FamilyViewModel>();

            CreateMap<DisputeViewModel, Dispute>().ReverseMap();

            /// <summary>Maps from <see cref="TraditionalCouncilViewModel"/> to <see cref="Domain.Entities.TraditionalCouncil"/>.</summary>
            CreateMap<Domain.Entities.TraditionalCouncil, TraditionalCouncilViewModel>()
                     .ForMember(dest => dest.PostalCode, opt => opt.MapFrom(src => src.Address.PostalCode))
                     .ForMember(dest => dest.StreetLine, opt => opt.MapFrom(src => src.Address.StreetLine))
                     .ForMember(dest => dest.Province, opt => opt.MapFrom(src => src.Address.Province))
                     .ForMember(dest => dest.AddressType, opt => opt.MapFrom(src => src.Address.AddressType));
            //Fix this mapping
            CreateMap<CommunityMember, CommunityMemberViewModel>()
            .ForMember(dest => dest.PhoneNumber, opt => opt.MapFrom(src => src.ContactDetails.PrimaryCellphoneNumber))
            .ForMember(dest => dest.Email, opt => opt.MapFrom(src => src.ContactDetails.Email))
            .ForMember(dest => dest.StreetLine, opt => opt.MapFrom(src => src.Address.StreetLine))
            .ForMember(dest => dest.City, opt => opt.MapFrom(src => src.Address.city))
            .ForMember(dest => dest.Province, opt => opt.MapFrom(src => src.Address.Province))
            .ForMember(dest => dest.PostalCode, opt => opt.MapFrom(src => src.Address.PostalCode))
            .ForMember(dest => dest.LastName, opt => opt.MapFrom(src => src.Family.Surname))
            .ForMember(dest => dest.FullName, opt => opt.MapFrom(src => src.Spouse != null ? src.Spouse.FullName : null)).ReverseMap();


            CreateMap<CreateCommunityMemberRequestViewModel, CommunityMember>()
            .ForMember(dest => dest.Id, opt => opt.Ignore()) 
            .ForMember(dest => dest.Children, opt => opt.Ignore()) 
            .ForMember(dest => dest.Spouse, opt => opt.Ignore())   
            .ForMember(dest => dest.Family, opt => opt.Ignore())
            .ForMember(dest => dest.ContactDetails, opt => opt.Ignore())
            .ForMember(dest => dest.Address, opt => opt.Ignore());

        }
    }

}
