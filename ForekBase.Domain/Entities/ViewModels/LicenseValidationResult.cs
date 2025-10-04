using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels
{
    public sealed record LicenseValidationResult(bool IsValid, string? Error, ProductKey? ActiveKey, int ActiveUserCount, int MaxAllowedUsers);
}

