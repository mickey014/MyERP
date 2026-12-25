namespace MyERP.Web.Modules.POS.ViewModels.Categories
{
    /// <summary>
    /// Read side: what the Create and Edit pages display. Posting the form
    /// sends a CategoryRequestDto (Application layer), not this class.
    /// </summary>
    public class CategoryFormViewModel
    {
        /// <summary>Null when creating; the category being edited otherwise.</summary>
        public int? Id { get; set; }

        public bool IsEdit => Id.HasValue;

        /// <summary>
        /// One-time key issued when the Create page is shown and posted back with the form,
        /// so submitting the same page twice creates only one category. Not used when editing.
        /// </summary>
        public Guid IdempotencyKey { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
    }
}
