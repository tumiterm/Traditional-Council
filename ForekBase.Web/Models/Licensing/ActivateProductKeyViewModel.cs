using System;
using System.ComponentModel.DataAnnotations;

namespace ForekBase.Web.Models.Licensing
{
    public class ActivateProductKeyViewModel
    {
        [Required, Display(Name = "Product Key"), MaxLength(64)]
        public string Key { get; set; }

        [Required]
        [Display(Name = "Tenant")]
        public Guid TenantId { get; set; }

        public string Message { get; set; }
        public bool Success { get; set; }
    }
}