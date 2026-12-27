using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyERP.Application.Queries.FollowUps;
using MyERP.Web.Configuration;
using MyERP.Web.ViewModels;

namespace MyERP.Web.ViewComponents
{
    /// <summary>
    /// The navbar bell: the signed-in user's follow-ups that are due today or
    /// overdue. It renders on every page, so it follows two rules: it costs two
    /// small count queries (and a third only when there is something to list),
    /// and it can never take a page down — if it fails, the bell just shows
    /// nothing, and the failure is logged.
    /// </summary>
    public class NotificationsViewComponent(
        ISender sender,
        IAuthorizationService authorization,
        ILogger<NotificationsViewComponent> logger) : ViewComponent
    {
        private const int MaxListed = 5;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var model = new NotificationsViewModel();

            try
            {
                var userId = UserClaimsPrincipal.GetUserId();

                // Follow-ups live on the CRM pipeline pages, so only people who can
                // open them have anything to be told about. Everyone else gets a
                // bell that is simply quiet.
                if (!string.IsNullOrEmpty(userId)
                    && (await authorization.AuthorizeAsync(UserClaimsPrincipal, resource: null, policyName: AppPolicies.CrmFull)).Succeeded)
                {
                    var due = await sender.Send(new GetDueFollowUpsForUserQuery(userId, MaxListed));
                    var today = Domain.Common.BusinessTime.Today;

                    model.Count = due.Count;
                    model.OverdueCount = due.OverdueCount;
                    model.Items = due.Items.Select(item =>
                    {
                        var daysLate = (today - item.DueDate.Date).Days;

                        return new NotificationItemViewModel
                        {
                            FollowUpID = item.FollowUpID,
                            Title = string.IsNullOrWhiteSpace(item.Notes) ? "Follow-up" : item.Notes,
                            Context = item.Context,
                            IsOverdue = daysLate > 0,
                            DueText = daysLate switch
                            {
                                <= 0 => "Due today",
                                1 => "1 day overdue",
                                _ => $"{daysLate} days overdue"
                            }
                        };
                    }).ToList();
                }
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "The notifications bell couldn't load; showing it empty.");
                model = new NotificationsViewModel();
            }

            return View(model);
        }
    }
}
