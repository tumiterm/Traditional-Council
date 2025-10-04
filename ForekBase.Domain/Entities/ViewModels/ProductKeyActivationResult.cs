using ForekBase.Domain.Entities.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels
{
    public sealed record ProductKeyActivationResult(bool Success,ProductKey? Entity,eProductKeyActivationCode Code, string Message);
}
