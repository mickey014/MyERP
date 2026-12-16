namespace MyERP.Application.Modules
{
    public class ModuleNavItemDto
    {
        public string Label { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;

        /// <summary>Authorization policy needed to see this link; null = everyone.</summary>
        public string? Policy { get; set; }
    }
}
