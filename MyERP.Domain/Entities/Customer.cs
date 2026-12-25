using System.Net.Mail;
using MyERP.Domain.Common;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class Customer
    {
        public const int FirstNameMaxLength = 100;
        public const int LastNameMaxLength = 100;
        public const int CompanyNameMaxLength = 150;
        public const int EmailMaxLength = 256;
        public const int PhoneMaxLength = 30;
        public const int AddressMaxLength = 300;
        public const int CityMaxLength = 100;

        private Customer()
        {
        }

        public int CustomerID { get; private set; }

        public string CustomerCode { get; private set; } = string.Empty;

        public string FirstName { get; private set; } = string.Empty;

        public string LastName { get; private set; } = string.Empty;

        /// <summary>Optional — set for B2B customers.</summary>
        public string? CompanyName { get; private set; }

        public string? Email { get; private set; }

        public string? Phone { get; private set; }

        public string? Address { get; private set; }

        public string? City { get; private set; }

        public bool IsActive { get; private set; } = true;

        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

        /// <summary>Key the quick-add command was sent with, so a replayed submit is harmless.</summary>
        public Guid? IdempotencyKey { get; private set; }

        // Navigation
        public ICollection<Sale> Sales { get; set; } = new List<Sale>();
        public ICollection<CustomerContact> Contacts { get; set; } = new List<CustomerContact>();
        public ICollection<CustomerNote> Notes { get; set; } = new List<CustomerNote>();
        public ICollection<CustomerTag> CustomerTags { get; set; } = new List<CustomerTag>();
        public ICollection<Lead> Leads { get; set; } = new List<Lead>();
        public ICollection<Opportunity> Opportunities { get; set; } = new List<Opportunity>();
        public ICollection<Activity> Activities { get; set; } = new List<Activity>();
        public ICollection<FollowUp> FollowUps { get; set; } = new List<FollowUp>();

        /// <summary>
        /// Creates a customer with a generated code. The code can be supplied
        /// instead for deterministic seed data.
        /// </summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public static Customer Create(
            string firstName,
            string lastName,
            string? phone,
            Guid? idempotencyKey = null,
            string? customerCode = null,
            string? companyName = null,
            string? email = null,
            string? address = null,
            string? city = null,
            bool isActive = true)
        {
            var customer = new Customer
            {
                CustomerCode = string.IsNullOrWhiteSpace(customerCode)
                    ? GenerateCustomerCode()
                    : customerCode.Trim(),
                IsActive = isActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IdempotencyKey = idempotencyKey
            };

            customer.SetDetails(firstName, lastName, companyName, email, phone, address, city);

            return customer;
        }

        public static string GenerateCustomerCode()
        {
            return $"CUST-{DateTime.UtcNow:yyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        }

        // Business behavior

        /// <summary>Changes the editable profile fields, enforcing the same rules as Create.</summary>
        /// <exception cref="DomainException">A value is not acceptable.</exception>
        public void Update(
            string firstName,
            string lastName,
            string? companyName,
            string? email,
            string? phone,
            string? address,
            string? city,
            bool isActive)
        {
            SetDetails(firstName, lastName, companyName, email, phone, address, city);

            IsActive = isActive;
            UpdatedAt = DateTime.UtcNow;
        }

        /// <summary>Adds a note to this customer's history.</summary>
        /// <exception cref="DomainException">The note is empty or too long.</exception>
        public CustomerNote AddNote(string note, string? createdBy = null)
        {
            var customerNote = CustomerNote.Create(CustomerID, note, createdBy);

            Notes.Add(customerNote);

            return customerNote;
        }

        /// <summary>A deactivated customer is hidden from new sales; history is kept.</summary>
        public void Deactivate()
        {
            IsActive = false;
            UpdatedAt = DateTime.UtcNow;
        }

        public void Activate()
        {
            IsActive = true;
            UpdatedAt = DateTime.UtcNow;
        }

        private void SetDetails(
            string firstName,
            string lastName,
            string? companyName,
            string? email,
            string? phone,
            string? address,
            string? city)
        {
            firstName = (firstName ?? string.Empty).Trim();
            lastName = (lastName ?? string.Empty).Trim();
            companyName = string.IsNullOrWhiteSpace(companyName) ? null : companyName.Trim();
            email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
            phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
            address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
            city = string.IsNullOrWhiteSpace(city) ? null : city.Trim();

            if (firstName.Length == 0)
            {
                throw new DomainException(ErrorKind.Validation, "First name is required.");
            }

            if (lastName.Length == 0)
            {
                throw new DomainException(ErrorKind.Validation, "Last name is required.");
            }

            if (firstName.Length > FirstNameMaxLength)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"First name cannot be longer than {FirstNameMaxLength} characters.");
            }

            if (lastName.Length > LastNameMaxLength)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Last name cannot be longer than {LastNameMaxLength} characters.");
            }

            if (companyName is { Length: > CompanyNameMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Company cannot be longer than {CompanyNameMaxLength} characters.");
            }

            if (email is { Length: > EmailMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Email cannot be longer than {EmailMaxLength} characters.");
            }

            if (email is not null && !MailAddress.TryCreate(email, out _))
            {
                throw new DomainException(ErrorKind.Validation, "Enter a valid email address.");
            }

            if (phone is { Length: > PhoneMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Phone cannot be longer than {PhoneMaxLength} characters.");
            }

            if (!ValidationLimits.IsValidContactPhone(phone))
            {
                throw new DomainException(ErrorKind.Validation, ValidationLimits.ContactPhoneMessage);
            }

            if (address is { Length: > AddressMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Address cannot be longer than {AddressMaxLength} characters.");
            }

            if (city is { Length: > CityMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"City cannot be longer than {CityMaxLength} characters.");
            }

            FirstName = firstName;
            LastName = lastName;
            CompanyName = companyName;
            Email = email;
            Phone = phone;
            Address = address;
            City = city;
        }
    }
}
