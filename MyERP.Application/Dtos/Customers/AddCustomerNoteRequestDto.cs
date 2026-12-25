using System.ComponentModel.DataAnnotations;
using MyERP.Domain.Entities;

namespace MyERP.Application.Dtos.Customers;

/// <summary>Write side: the note a caller adds to a customer's profile.</summary>
public class AddCustomerNoteRequestDto
{
    [Required(ErrorMessage = "Write something before saving a note.")]
    [StringLength(CustomerNote.NoteMaxLength)]
    public string Note { get; set; } = string.Empty;
}
