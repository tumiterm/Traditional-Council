using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels
{
    public class FamilyViewModel
    {
        public Guid familyId { get; set; }
        public string surname { get; set; }
        public string identifier { get; set; }
        public List<CommunityMember> members { get; set; }
    }
}
