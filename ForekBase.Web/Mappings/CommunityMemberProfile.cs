// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the CommunityMemberProfile mapping configuration

#region Usings
using AutoMapper;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels.Community;
using System.Linq;
#endregion

namespace ForekBase.Web.Mappings
{
    /// <summary>
    /// Maps <see cref="CommunityMember"/> onto <see cref="CommunityMemberViewModel"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This replaces the blanket <c>CreateMap&lt;CommunityMemberViewModel, CommunityMember&gt;().ReverseMap()</c>
    /// that previously covered this pair. That map could not flatten, which produced two
    /// different and incomplete shapes of the same view model depending on which service
    /// method built it:
    /// </para>
    /// <list type="bullet">
    /// <item>
    /// <c>GetCommunityMemberByIdAsync</c> projected by hand and filled the flat fields
    /// (<c>City</c>, <c>StreetLine</c>, <c>Email</c>, …) but left the <c>Address</c> and
    /// <c>ContactDetails</c> navigation properties null — so the details view, which reads
    /// <c>member.Address?.StreetLine</c> and <c>member.ContactDetails?.Email</c>, rendered
    /// a blank address and blank email.
    /// </item>
    /// <item>
    /// <c>GetCommunityMemberByIdNumberAsync</c> used AutoMapper and filled the navigation
    /// properties but left every flat field empty — so the residence and employment letters,
    /// which read <c>member.StreetLine</c> and <c>member.PostalCode</c>, printed blanks.
    /// </item>
    /// </list>
    /// <para>
    /// One mapping now fills both halves, so every consumer sees a complete view model
    /// whichever way the member was looked up.
    /// </para>
    /// <para>
    /// Only the read direction is configured. Writes are applied field by field in
    /// <c>CommunityMembersService.UpdateCommunityMemberAsync</c>, because mapping a view
    /// model back over a loaded entity silently nulled the child navigations and marked
    /// unrelated <c>Ward</c>, <c>Village</c> and <c>Qualification</c> rows as modified.
    /// </para>
    /// </remarks>
    public sealed class CommunityMemberProfile : Profile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="CommunityMemberProfile"/> class.
        /// </summary>
        public CommunityMemberProfile()
        {
            CreateMap<CommunityMember, CommunityMemberViewModel>()
                // Address — the entity spells the column "city" in lower case.
                .ForMember(d => d.StreetLine, o => o.MapFrom(s => s.Address != null ? s.Address.StreetLine : null))
                .ForMember(d => d.City, o => o.MapFrom(s => s.Address != null ? s.Address.city : null))
                .ForMember(d => d.PostalCode, o => o.MapFrom(s => s.Address != null ? s.Address.PostalCode : 0))
                .ForMember(d => d.Province, o => o.MapFrom(s => s.Address != null ? s.Address.Province : default))

                // Contact details.
                .ForMember(d => d.Email, o => o.MapFrom(s => s.ContactDetails != null ? s.ContactDetails.Email : null))
                .ForMember(d => d.PhoneNumber, o => o.MapFrom(s => s.ContactDetails != null ? s.ContactDetails.PrimaryCellphoneNumber : null))

                // Qualification.
                .ForMember(d => d.QualificationName, o => o.MapFrom(s => s.Qualification != null ? s.Qualification.Name : null))
                .ForMember(d => d.HighSchoolName, o => o.MapFrom(s => s.Qualification != null ? s.Qualification.HighSchoolName : null))
                .ForMember(d => d.HighestGradePassed, o => o.MapFrom(s => s.Qualification != null ? s.Qualification.HighestGradePassed : default))
                .ForMember(d => d.HasPostMatricQualification, o => o.MapFrom(s => s.Qualification != null && s.Qualification.HasPostMatricQualification))
                .ForMember(d => d.Status, o => o.MapFrom(s => s.Qualification != null ? s.Qualification.Status : default))

                // Names differ between entity and view model.
                .ForMember(d => d.YearOfOccupancy, o => o.MapFrom(s => s.YearOfDwellership))

                // Deliberately NOT mapped from Children.Count.
                //
                // CommunityMember.Spouse and CommunityMember.Children are the two ends of a
                // single self-referencing relationship:
                //     HasOne(Spouse).WithMany(Children).HasForeignKey(SpouseId)
                // so Children holds every member who names this member as their *spouse*,
                // not their offspring. Mapping it here would report a spouse count as a
                // child count. There is no parent/child foreign key on Members; family
                // structure belongs on the existing Family entity, which already has a
                // CommunityMembers collection and a FamilyId column on Members.
                .ForMember(d => d.NumberOfChildren, o => o.Ignore())

                // No counterpart on the entity; left to the caller.
                .ForMember(d => d.Suburb, o => o.Ignore())
                .ForMember(d => d.Country, o => o.Ignore());
        }
    }
}
