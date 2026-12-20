using System.ComponentModel.DataAnnotations;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;

namespace MyERP.Web.Modules.CRM.ViewModels.Customers
{
    /// <summary>
    /// Read side: what the Create and Edit pages display. Posting the form
    /// sends a CustomerRequestDto (Application layer), not this class.
    /// </summary>
    public class CustomerFormViewModel
    {
        /// <summary>Null when creating; the customer being edited otherwise.</summary>
        public int? Id { get; set; }

        public bool IsEdit => Id.HasValue;

        /// <summary>Shown read-only on Edit; assigned automatically on create.</summary>
        public string? CustomerCode { get; set; }

        /// <summary>
        /// One-time key issued when the Create page is shown and posted back with
        /// the form, so submitting the same page twice creates only one customer.
        /// Not used when editing.
        /// </summary>
        public Guid IdempotencyKey { get; set; }

        [Required, StringLength(Customer.FirstNameMaxLength)]
        public string FirstName { get; set; } = string.Empty;

        [Required, StringLength(Customer.LastNameMaxLength)]
        public string LastName { get; set; } = string.Empty;

        [StringLength(Customer.CompanyNameMaxLength)]
        public string? CompanyName { get; set; }

        [StringLength(Customer.EmailMaxLength)]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string? Email { get; set; }

        [StringLength(Customer.PhoneMaxLength)]
        [ContactPhone]
        public string? Phone { get; set; }

        [StringLength(Customer.AddressMaxLength)]
        public string? Address { get; set; }

        [StringLength(Customer.CityMaxLength)]
        public string? City { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
