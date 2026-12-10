using MyERP.Domain.Entities;
using MyERP.Domain.Enums;
using MyERP.Domain.Exceptions;

namespace MyERP.UnitTests.Domain;

public class CustomerNoteTests
{
    [Fact]
    public void Create_TrimsNoteAndSetsFields()
    {
        var note = CustomerNote.Create(3, "  Follow up next week  ", "user-1");

        Assert.Equal(3, note.CustomerID);
        Assert.Equal("Follow up next week", note.Note);
        Assert.Equal("user-1", note.CreatedBy);
    }

    [Fact]
    public void Create_WithoutAuthor_LeavesCreatedByNull()
    {
        var note = CustomerNote.Create(3, "Called customer");

        Assert.Null(note.CreatedBy);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Blank_ThrowsValidation(string text)
    {
        var exception = Assert.Throws<DomainException>(() => CustomerNote.Create(3, text));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }

    [Fact]
    public void Create_Overlong_ThrowsValidation()
    {
        var exception = Assert.Throws<DomainException>(() =>
            CustomerNote.Create(3, new string('a', CustomerNote.NoteMaxLength + 1)));

        Assert.Equal(ErrorKind.Validation, exception.Kind);
    }
}
