namespace MyERP.Application.ReadModels.Categories;

/// <summary>What the category queries return: one row as the screens need it.</summary>
public class CategoryReadModel
{
    public int CategoryID { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ProductCount { get; set; }
}
