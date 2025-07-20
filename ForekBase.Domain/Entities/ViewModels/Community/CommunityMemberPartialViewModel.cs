using System;

namespace ForekBase.Domain.Entities.ViewModels.Community
{
    /// <summary>
    /// Represents a simplified view model containing partial information about a community member.
    /// </summary>
    public record CommunityMemberPartialViewModel
    {
        /// <summary>
        /// Gets or sets the unique identifier of the community member.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Gets or sets the first name of the community member.
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// Gets or sets the last name of the community member.
        /// </summary>
        public string LastName { get; set; }
    }

}
