namespace MyERP.Web.ViewModels
{
    /// <summary>What the navbar bell shows for the signed-in user.</summary>
    public class NotificationsViewModel
    {
        public int Count { get; set; }
        public int OverdueCount { get; set; }
        public List<NotificationItemViewModel> Items { get; set; } = [];

        public int MoreCount => Math.Max(0, Count - Items.Count);

        /// <summary>The badge text: a count, capped so it never overflows the little circle.</summary>
        public string BadgeText => Count > 9 ? "9+" : Count.ToString();
    }

    public class NotificationItemViewModel
    {
        public int FollowUpID { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Context { get; set; } = string.Empty;
        public string DueText { get; set; } = string.Empty;
        public bool IsOverdue { get; set; }
    }
}
