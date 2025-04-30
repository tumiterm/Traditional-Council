// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/12/2025 14:13 PM
// Purpose:         Defines the Shared Class

#region Usings
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities.Enums
{
    #region AddressType
    public enum eAddressType
    {
        Postal, Residential
    }
    #endregion
    #region Culture
    public enum eCulture
    {
        Zulu, Xhosa, Sotho, Tswana, Venda, Tsonga, Ndebele, Swati, Afrikaner, Khoisan
    }
    #endregion
    #region Gender
    public enum eGender
    {
        Male,
        Femlale,
        Other
    }

    #endregion
    #region Grade
    public enum eGrade
    {
        [Display(Name = "No Formal Schooling")]
        NoFormalSchooling,
        Grade1, Grade2, Grade3, Grade4, Grade5, Grade6, Grade7, Grade8, Grade9, Grade10, Grade11, Grade12
    }

    #endregion
    #region Language
    public enum eLanguage
    {
        Setswana, Sepedi, Sesotho, IsiZulu, XiTsonga, IsiNdebele, TsiVhenda, IsiXhosa, IsiSwati
    }
    #endregion
    #region MunicipalityCategory

    /// <summary>
    /// Represents the different categories of municipalities in South Africa.
    /// </summary>
    public enum eMunicipalityCategory
    {
        Metropolitan,
        District,
        Local
    }

    #endregion
    #region OffenceDegree

    /// <summary>
    /// Represents the different categories of municipalities in South Africa.
    /// </summary>
    public enum eOffenceDegree
    {
        NotSerious,
        Local
    }

    #endregion
    #region Titles
    public enum eTitle
    {
        Mr, Miss, Ms, Ps, Dr, Sir
    }
    #endregion
    #region Traditional Members Positions
    /// <summary>
    /// Specifies the possible positions for a Traditional Council Member.
    /// </summary>
    public enum eTraditionalCouncilMemberPosition
    {
        /// <summary>
        /// Represents a generic council member.
        /// </summary>
        Member,

        /// <summary>
        /// Represents the Chairperson of the Traditional Council.
        /// </summary>
        Chairperson,

        /// <summary>
        /// Represents the Deputy Chairperson of the Traditional Council.
        /// </summary>
        DeputyChairperson,

        /// <summary>
        /// Represents the Secretary of the Traditional Council.
        /// </summary>
        Secretary,

        /// <summary>
        /// Represents the Treasurer of the Traditional Council.
        /// </summary>
        Treasurer
    }
    #endregion
    #region Tribes
    public enum eTribes
    {
        Xhosa,
        Zulu,
        Ndebele, Sotho, BaPedi, BaTswana, Tsonga, Swazi
    }

    #endregion
    #region Provinces
    public enum eProvince
    {
        Mpumalanga, Gauteng, Limpopo,
        [Display(Name = "Free State")]
        FS,
        [Display(Name = "Western Cape")]
        WC,
        [Display(Name = "Eastern Cape")]
        EC,
        [Display(Name = "Northern Cape")]
        NC,
        [Display(Name = "North West")]
        NW,
        [Display(Name = "KwaZulu-Natal")]
        KZN

    }
    #endregion
    #region QuestionType
    public enum QuestionType
    {
        MultipleChoice,
        Rating,
        OpenText
    }

    #endregion
    #region QualificationStatus
    public enum eStatus
    {
        NotApplicable,
        Completed,
        Pending,
        Incomplete
    }

    #endregion
    #region Race
    public enum eSouthAfricanRace
    {
        BlackAfrican,
        Coloured,
        IndianOrAsian,
        White,
        Other
    }

    #endregion
    #region Verdict
    public enum eVerdict
    {
        Started,
        Guilty,
        NotGuilty,
        InsufficientEvidence,
        Dissolved,
        Other
    }

    #endregion

}
