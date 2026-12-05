using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.Domain.Entities
{
    public class Category
    {
        public const int NameMaxLength = 100;
        public const int DescriptionMaxLength = 500;

        // EF Core uses this; application code creates categories with Create().
        private Category()
        {
        }

        public int CategoryID { get; set; }
        public string Name { get; private set; } = string.Empty;
        public string? Description { get; private set; }
        public bool IsActive { get; private set; } = true;
        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;

        public ICollection<Product> Products { get; set; } = new List<Product>();

        /// <summary>Creates a category, enforcing the business rules.</summary>
        /// <exception cref="DomainException">The name or description is not acceptable.</exception>
        public static Category Create(string name, string? description)
        {
            var category = new Category();
            category.SetDetails(name, description);
            return category;
        }

        /// <summary>Changes name and description, enforcing the same rules as Create.</summary>
        /// <exception cref="DomainException">The name or description is not acceptable.</exception>
        public void Update(string name, string? description)
        {
            SetDetails(name, description);
        }

        /// <summary>
        /// A deactivated category is no longer offered for new products; existing
        /// products keep it until changed. Safe to repeat.
        /// </summary>
        public void Deactivate()
        {
            IsActive = false;
        }

        public void Activate()
        {
            IsActive = true;
        }

        private void SetDetails(string name, string? description)
        {
            name = (name ?? string.Empty).Trim();
            description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

            if (name.Length == 0)
            {
                throw new DomainException(ErrorKind.Validation, "Category name is required.");
            }

            if (name.Length > NameMaxLength)
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Category name cannot be longer than {NameMaxLength} characters.");
            }

            if (description is { Length: > DescriptionMaxLength })
            {
                throw new DomainException(
                    ErrorKind.Validation,
                    $"Description cannot be longer than {DescriptionMaxLength} characters.");
            }

            Name = name;
            Description = description;
        }
    }
}
