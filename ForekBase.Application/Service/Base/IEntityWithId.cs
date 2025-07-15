using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Application.Service.Base
{
    public interface IEntityWithId
    {
        Guid Id { get; set; }
    }
}
