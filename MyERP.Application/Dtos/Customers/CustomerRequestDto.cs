using System.ComponentModel.DataAnnotations;
using MyERP.Application.Validation;
using MyERP.Domain.Entities;

namespace MyERP.Application.Dtos.Customers;

/// <summary>
/// Write side: the data a caller sends to create or change a customer.
/// It is the payload of <c>CreateCustomerCommand</c> and
/// <c>UpdateCustomerCommand</c>; which customer is being changed travels
/// separately, as the command's id. The attributes give callers (e.g. MVC model
/// binding) the same limits the domain enforces.
/// </summary>
public class CustomerRequestDto
{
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
