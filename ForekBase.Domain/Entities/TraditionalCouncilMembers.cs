using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities
{
    [Table("CouncilMembers", Schema = "MasterData")]

    public class TraditionalCouncilMembers
    {
        public Guid Id { get; set; }
        public Guid TraditionalCouncilId { get; set; }
        public TraditionalCouncil TraditionalCouncil { get; set; }
        public Guid CommunityMemberId { get; set; }
        public CommunityMember CommunityMember { get; set; }
    }
}
