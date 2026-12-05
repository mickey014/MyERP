using System.ComponentModel.DataAnnotations;
using MyERP.Domain.Entities;

namespace MyERP.Application.Dtos.Categories;

/// <summary>
/// Write side: the data a caller sends to create or change a category.
/// It is the payload of <c>CreateCategoryCommand</c> and <c>UpdateCategoryCommand</c>;
/// which category is being changed travels separately, as the command's id.
/// The attributes give callers (e.g. MVC model binding) the same limits the
/// domain enforces.
/// </summary>
public class CategoryRequestDto
{
    [Required, StringLength(Category.NameMaxLength)]
    public string Name { get; set; } = string.Empty;

    [StringLength(Category.DescriptionMaxLength)]
    public string? Description { get; set; }
}
