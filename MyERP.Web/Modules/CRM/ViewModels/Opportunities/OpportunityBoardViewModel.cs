using MyERP.Domain.Entities;

namespace MyERP.Web.Modules.CRM.ViewModels.Opportunities
{
    /// <summary>The opportunities board and its three headline figures.</summary>
    public class OpportunityBoardViewModel
    {
        public string PageTitle => "Opportunities";

        public string PageDescription =>
            "The sales pipeline — move a deal along as it progresses.";

        public string? Search { get; set; }

        public bool Mine { get; set; }

        /// <summary>Count and value of deals still in play (not Won or Lost).</summary>
        public int OpenCount { get; set; }
        public decimal OpenValue { get; set; }
        public decimal WonValue { get; set; }

        public IReadOnlyList<OpportunityColumnViewModel> Columns { get; set; } = [];
    }

    /// <summary>One stage column on the board.</summary>
    public class OpportunityColumnViewModel
    {
        public int OpportunityStageID { get; set; }
        public string Name { get; set; } = string.Empty;

        /// <summary>True for the Won and Lost stages.</summary>
        public bool IsClosed { get; set; }

        public int Count => Cards.Count;

        public decimal TotalValue { get; set; }
        public IReadOnlyList<OpportunityCardViewModel> Cards { get; set; } = [];

        public string CssModifier => Name switch
        {
            OpportunityStage.WonName => "pipeline__column--won",
            OpportunityStage.LostName => "pipeline__column--lost",
            _ => string.Empty
        };
    }

    /// <summary>One deal card on the board.</summary>
    public class OpportunityCardViewModel
    {
        public int OpportunityID { get; set; }
        public string Name { get; set; } = string.Empty;
        public int CustomerID { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public decimal EstimatedValue { get; set; }
        public DateTime? ExpectedCloseDate { get; set; }
        public int OpportunityStageID { get; set; }
        public string? OwnerName { get; set; }

        /// <summary>Open deal whose expected close date is already past.</summary>
        public bool IsOverdue { get; set; }
    }
}
