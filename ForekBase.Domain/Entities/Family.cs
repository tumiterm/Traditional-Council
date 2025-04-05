using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace ForekBase.Domain.Entities
{
    [Table("Families", Schema = "MasterData")]

    public class Family
    {
        public Guid Id { get; set; }
        public string Surname { get; set; }
        public string FamilyIdentifier { get; set; }
        public Guid VillageId { get; set; }
        public Village Village { get; set; }
        public List<CommunityMember> CommunityMembers { get; set; } = new List<CommunityMember>();
    }
}
