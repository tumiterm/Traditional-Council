// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the BeneficiaryProfile mapping configuration

#region Usings
using AutoMapper;
using ForekBase.Domain.Entities;
using ForekBase.Domain.Entities.ViewModels;
#endregion

namespace ForekBase.Web.Mappings
{
    /// <summary>
    /// Maps <see cref="Beneficiary"/> onto <see cref="BeneficiaryViewModel"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This replaces two registrations in <c>MappingProfiles</c>:
    /// </para>
    /// <list type="bullet">
    /// <item>
    /// <c>CreateMap&lt;BeneficiaryViewModel, Beneficiary&gt;().ReverseMap()</c>, which could
    /// not work in either direction. The view model holds <c>Address</c>, <c>ContactNumber</c>
    /// and <c>Email</c> as flat strings, while the entity holds an <c>Address</c> and a
    /// <c>Contact</c> entity. Writing, AutoMapper had to turn a string into an
    /// <c>Address</c>; reading, it fell back to <c>ToString()</c>, so the view model's address
    /// became the type name.
    /// </item>
    /// <item>
    /// <c>CreateMap&lt;ICollection&lt;BeneficiaryViewModel&gt;, Beneficiary&gt;()</c> — a
    /// collection mapped to a single entity, which is not a meaningful mapping at all.
    /// </item>
    /// </list>
    /// <para>
    /// Only the read direction is configured. The entity is built and updated field by field
    /// in <c>BeneficiaryService</c>, so a flat view model cannot silently clobber the child
    /// records.
    /// </para>
    /// </remarks>
    public sealed class BeneficiaryProfile : Profile
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BeneficiaryProfile"/> class.
        /// </summary>
        public BeneficiaryProfile()
        {
            CreateMap<Beneficiary, BeneficiaryViewModel>()
                // Flattened from the child records rather than stringified.
                .ForMember(d => d.Address, o => o.MapFrom(s => s.Address != null ? s.Address.StreetLine : null))
                .ForMember(d => d.ContactNumber, o => o.MapFrom(s => s.Contact != null ? s.Contact.PhoneNumber : null))
                .ForMember(d => d.Email, o => o.MapFrom(s => s.Contact != null ? s.Contact.Email : null));
        }
    }
}
