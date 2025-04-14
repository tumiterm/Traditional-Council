
#region Usings
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
#endregion

namespace ForekBase.Domain.Entities
{
    [Table("Contacts", Schema = "MasterData")]
    public class ContactDetails
    {
        public Guid Id { get; set; }
        public string PrimaryCellphoneNumber { get; set; }
        public string? SecondaryCellphoneNumber { get; set; }
        public string? Email {  get; set; }



    }
}
