using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels
{
    public record ContactViewModel
    {
        public string Email { get; set; }
        public string CellphoneNumber { get; set; }
    }
}
