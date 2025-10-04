using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ForekBase.Domain.Entities.ViewModels.Authentication
{
    public record ActivateLicenseViewModel
    {
        [Required, MaxLength(64)]
        [Display(Name = "Product Key")]
        public string Key { get; set; }

        [Required]
        [Display(Name = "Tenant")]
        public Guid TenantId { get; set; }

        public List<TenantOptionViewModel> Tenants { get; set; } = new();
        public ProductKeyDto ActiveKey { get; set; }

        public string Message { get; set; }
        public bool Success { get; set; }
    }
}
