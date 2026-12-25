
namespace MyERP.Domain.Modules
{
    public class Module
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string ButtonText { get; set; } = string.Empty;

        public bool IsEnabled { get; set; }

        public string? Badge { get; set; }

        public string ColorTheme { get; set; } = string.Empty;

        public List<string> Features { get; set; } = [];

        /// <summary>Policy needed to see this card on the launcher; null = everyone.</summary>
        public string? RequiredPolicy { get; set; }
    }
}
