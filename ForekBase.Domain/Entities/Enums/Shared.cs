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

    #region QuestionType
    public enum QuestionType
    {
        MultipleChoice,
        Rating,
        OpenText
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

    #region Tribes
    public enum eTribes
    {
        Xhosa,
        Zulu,
        Ndebele, Sotho, BaPedi, BaTswana, Tsonga, Swazi
    }

    #endregion

    #region Titles
    public enum eTitle
    {
        Mr, Miss,Ms,Ps,Dr,Sir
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

    #region Provinces
    public enum eProvince
    {
        Mpumalanga,Gauteng,Limpopo,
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

    #region AddressType
    public enum eAddressType
    {
        Postal, Residential
    }
    #endregion

    #region Language
    public enum eLanguage
    {
        Setswana, Sepedi, Sesotho, IsiZulu, XiTsonga, IsiNdebele, TsiVhenda, IsiXhosa, IsiSwati
    }
    #endregion

    #region Culture
    public enum eCulture
    {
        Zulu, Xhosa, Sotho, Tswana, Venda, Tsonga, Ndebele, Swati, Afrikaner, Khoisan
    }
    #endregion

    



}
