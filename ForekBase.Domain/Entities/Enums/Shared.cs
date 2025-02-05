// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Created By:      IF Oliphant (on IFOliphantPC)
// Created Date:    01/12/2025 14:13 PM
// Purpose:         Defines the Chief Class

#region Usings
using System;
using System.Collections.Generic;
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
}
