// <copyright>
//     Copyright © Forek ICT.
// </copyright>
// Purpose:         Defines the IPerson interface

#region Usings
using ForekBase.Domain.Entities.Enums;
#endregion

namespace ForekBase.Domain.Entities.Common
{
    /// <summary>
    /// The person details shared by every human the system records.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>CommunityMember</c>, <c>Chief</c>, <c>Headsman</c> and <c>Councillor</c> each
    /// re-declare the same handful of person fields, and each drifted while doing so:
    /// </para>
    /// <list type="bullet">
    /// <item><c>Chief</c> had no first-name field at all and overloaded <c>IEntity.Name</c> — the record label — as the given name.</item>
    /// <item><c>Councillor</c> spells it <c>IdNumber</c> where the others use <c>IDNumber</c>, so they are different columns.</item>
    /// <item><c>Headsman</c> has neither an ID number nor a gender.</item>
    /// <item><c>Councillor</c> holds a phone number and email inline, while <c>CommunityMember</c> uses a <c>ContactDetails</c> foreign key.</item>
    /// </list>
    /// <para>
    /// This interface unifies the <i>behaviour</i> — one validator, one display-name
    /// formatter, one set of length rules — without changing the schema, so the duplication
    /// stops producing divergent bugs straight away.
    /// </para>
    /// <para>
    /// It is not the whole answer. The schema-level fix is to stop duplicating people at all:
    /// a chief, headman or councillor is a community member who holds an office, which is
    /// what <c>TraditionalCouncilMembers</c> already models by pointing at a
    /// <c>CommunityMember</c>. That consolidation touches four features and live data, so it
    /// is tracked separately rather than smuggled into this slice.
    /// </para>
    /// </remarks>
    public interface IPerson
    {
        /// <summary>Gets or sets the person's form of address.</summary>
        eTitle Title { get; set; }

        /// <summary>Gets or sets the person's given name.</summary>
        string FullName { get; set; }

        /// <summary>Gets or sets the person's surname.</summary>
        string LastName { get; set; }

        /// <summary>
        /// Gets or sets the person's South African ID number, or a passport number for a
        /// foreign national. May be null where the record does not capture one.
        /// </summary>
        string IDNumber { get; set; }
    }
}
