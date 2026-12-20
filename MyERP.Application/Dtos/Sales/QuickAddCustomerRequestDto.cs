using System.ComponentModel.DataAnnotations;
using MyERP.Application.Validation;

namespace MyERP.Application.Dtos.Sales
{
    /// <summary>Quick-add of a walk-in customer from the Terminal.</summary>
    public class QuickAddCustomerRequestDto
    {
        [Required(ErrorMessage = "First name is required.")]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [StringLength(30)]
        [ContactPhone]
        public string? Phone { get; set; }

        /// <summary>Generated once per add in the browser and reused on retries.</summary>
        public Guid IdempotencyKey { get; set; }
    }
}
