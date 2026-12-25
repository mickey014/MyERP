using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.UnitTests.Domain;

public class CategoryTests
{
    [Fact]
    public void Create_TrimsValues_AndDefaultsToActive()
    {
        var category = Category.Create("  Beverages  ", "  Cold drinks  ");

        Assert.Equal("Beverages", category.Name);
        Assert.Equal("Cold drinks", category.Description);
        Assert.True(category.IsActive);
    }

    [Fact]
    public void Create_BlankDescription_BecomesNull()
    {
        var category = Category.Create("Snacks", "   ");

        Assert.Null(category.Description);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyName_ThrowsValidation(string name)
    {
        var exception = Assert.Throws<DomainException>(() => Category.Create(name, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_NameTooLong_ThrowsValidation()
    {
        var name = new string('a', Category.NameMaxLength + 1);

        var exception = Assert.Throws<DomainException>(() => Category.Create(name, null));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_DescriptionTooLong_ThrowsValidation()
    {
        var description = new string('a', Category.DescriptionMaxLength + 1);

        var exception = Assert.Throws<DomainException>(() => Category.Create("Food", description));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Update_ReplacesNameAndDescription()
    {
        var category = Category.Create("Old", "Old description");

        category.Update(" New ", null);

        Assert.Equal("New", category.Name);
        Assert.Null(category.Description);
    }

    [Fact]
    public void DeactivateAndActivate_ToggleFlag()
    {
        var category = Category.Create("Food", null);

        category.Deactivate();
        Assert.False(category.IsActive);

        category.Activate();
        Assert.True(category.IsActive);
    }
}
