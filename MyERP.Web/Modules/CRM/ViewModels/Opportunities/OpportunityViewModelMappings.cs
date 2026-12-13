using Microsoft.AspNetCore.Mvc.Rendering;
using MyERP.Application.Dtos.Opportunities;
using MyERP.Application.ReadModels.Opportunities;

namespace MyERP.Web.Modules.CRM.ViewModels.Opportunities
{
    /// <summary>
    /// The only place that builds opportunity view models, from application
    /// read models (when a page is first shown) or from a posted request DTO
    /// (when a form is shown again after an error).
    /// </summary>
    public static class OpportunityViewModelMappings
    {
        public static OpportunityBoardViewModel ToBoardViewModel(
            this OpportunityBoardReadModel board,
            string? search) => new()
        {
            Search = search,
            OpenCount = board.OpenCount,
            OpenValue = board.OpenValue,
            WonValue = board.WonValue,
            Columns = board.Columns
                .Select(column => new OpportunityColumnViewModel
                {
                    OpportunityStageID = column.OpportunityStageID,
                    Name = column.Name,
                    IsClosed = column.IsClosed,
                    TotalValue = column.TotalValue,
                    Cards = column.Cards
                        .Select(card => new OpportunityCardViewModel
                        {
                            OpportunityID = card.OpportunityID,
                            Name = card.Name,
                            CustomerID = card.CustomerID,
                            CustomerName = card.CustomerName,
                            EstimatedValue = card.EstimatedValue,
                            ExpectedCloseDate = card.ExpectedCloseDate,
                            OpportunityStageID = card.OpportunityStageID,
                            IsOverdue = card.IsOverdue
                        })
                        .ToList()
                })
                .ToList()
        };

        /// <summary>The Edit page, pre-filled with the deal as it is stored.</summary>
        public static OpportunityFormViewModel ToFormViewModel(
            this OpportunityReadModel opportunity) => new()
        {
            Id = opportunity.OpportunityID,
            CustomerId = opportunity.CustomerID,
            Name = opportunity.Name,
            OpportunityStageId = opportunity.OpportunityStageID,
            EstimatedValue = opportunity.EstimatedValue,
            ExpectedCloseDate = opportunity.ExpectedCloseDate,
            Description = opportunity.Description
        };

        /// <summary>The form shown again after a failed post, keeping what the user typed.</summary>
        public static OpportunityFormViewModel ToFormViewModel(
            this OpportunityRequestDto request,
            int? opportunityId = null,
            Guid idempotencyKey = default) => new()
        {
            Id = opportunityId,
            IdempotencyKey = idempotencyKey,
            CustomerId = request.CustomerId,
            Name = request.Name,
            OpportunityStageId = request.OpportunityStageId,
            EstimatedValue = request.EstimatedValue,
            ExpectedCloseDate = request.ExpectedCloseDate,
            Description = request.Description
        };

        /// <summary>Fills both dropdowns, marking the current choices.</summary>
        public static void ApplyOptions(
            this OpportunityFormViewModel form,
            OpportunityFormOptionsReadModel options)
        {
            form.StageOptions = options.Stages
                .Select(option => new SelectListItem(
                    option.Name,
                    option.Id.ToString(),
                    option.Id == form.OpportunityStageId))
                .ToList();

            var customers = new List<SelectListItem>
            {
                new("-- Select a customer --", string.Empty, form.CustomerId is null)
            };

            customers.AddRange(options.Customers
                .Select(option => new SelectListItem(
                    option.Name
                        + (option.IsActive ? string.Empty : " (inactive)")
                        + $" — {option.CustomerCode}",
                    option.Id.ToString(),
                    option.Id == form.CustomerId)));

            form.CustomerOptions = customers;
        }
    }
}
