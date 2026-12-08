using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class Customer
    {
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
        /// <exception cref="DomainException">The name is missing or too long.</exception>
        public static Customer Create(
            string firstName,
            string lastName,
            string? phone,
            Guid? idempotencyKey = null,
            string? customerCode = null)
        {
            firstName = (firstName ?? string.Empty).Trim();
            lastName = (lastName ?? string.Empty).Trim();
            phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

            if (firstName.Length == 0)
            {
                throw new DomainException(ErrorKind.Validation, "First name is required.");
            }

            if (lastName.Length == 0)
            {
                throw new DomainException(ErrorKind.Validation, "Last name is required.");
            }

            if (firstName.Length > 100)
            {
                throw new DomainException(ErrorKind.Validation, "First name cannot be longer than 100 characters.");
            }

            if (lastName.Length > 100)
            {
                throw new DomainException(ErrorKind.Validation, "Last name cannot be longer than 100 characters.");
            }

            if (phone is { Length: > 30 })
            {
                throw new DomainException(ErrorKind.Validation, "Phone cannot be longer than 30 characters.");
            }

            return new Customer
            {
                CustomerCode = string.IsNullOrWhiteSpace(customerCode)
                    ? GenerateCustomerCode()
                    : customerCode.Trim(),
                FirstName = firstName,
                LastName = lastName,
                Phone = phone,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow,
                IdempotencyKey = idempotencyKey
            };
        }

        public static string GenerateCustomerCode()
        {
            return $"CUST-{DateTime.UtcNow:yyMMdd}-{Guid.NewGuid().ToString("N")[..5].ToUpperInvariant()}";
        }

        // Business behavior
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
    }
}
