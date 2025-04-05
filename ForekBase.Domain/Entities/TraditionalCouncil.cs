using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities
{
    [Table("TraditionalCouncil", Schema = "MasterData")]

    public class TraditionalCouncil
    {
        public Guid Id { get; set; }
        public Guid VillageId { get; set; }
        public Village Village { get; set; }
        public List<TraditionalCouncilMembers> Members { get; set; } = new();
        public TraditionalCouncilOffice Office { get; set; }
    }
}
