using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Seeding;

/// <summary>
/// Gives the CRM pipeline something to look at on a fresh database: a few
/// leads across the status chips (one captured for a demo customer so the
/// profile's Leads tab has a row), a few deals across the opportunity board,
/// and some logged activities/follow-ups so the profile's other tabs and the
/// activity lists are not empty. Safe to run repeatedly — a row is only added
/// when its name (or, for follow-ups, its notes) is not there yet.
/// </summary>
public sealed class CrmDemoSeeder(ILogger<CrmDemoSeeder> logger) : ISeeder
{
    public string Feature => SeederFeatures.CrmDemo;

    public int Order => 50;

    /// <summary>The customer the demo leads and deals were captured for, when it exists.</summary>
    private const string DemoCustomerCode = "CUST-DEMO-001";

    private static readonly (string LeadName, string Status, string? Source, string? Email, string? Phone, decimal? EstimatedValue, bool ForDemoCustomer)[] Leads =
    [
        ("Maria Santos", "Qualified", "Referral", "maria.santos@example.com", "0917-000-0001", 25000m, true),
        ("Acme Trading", "New", "Website", "hello@acmetrading.example", "0917-100-0001", 150000m, false),
        ("Carlo Mendoza", "Contacted", "Social Media", null, "0917-100-0002", 28000m, false),
        ("Bayanihan Foods", "Lost", "Walk-in", null, "0917-100-0003", null, false)
    ];

    /// <summary>
    /// Demo deals spread across the board. DaysToClose is measured from today,
    /// so the open pipeline always has sensible (and one overdue) dates.
    /// </summary>
    private static readonly (string Name, string Stage, decimal EstimatedValue, int DaysToClose, bool ForDemoCustomer)[] Opportunities =
    [
        ("Maria Santos — office supplies renewal", "Negotiation", 48000m, 12, true),
        ("Acme Trading — annual contract", "Proposal", 150000m, 30, false),
        ("Carlo Mendoza — starter package", "Qualified", 28000m, -5, false),
        ("Bayanihan Foods — restock deal", "Won", 92000m, -10, false),
        ("Northwind Pilots — pilot program", "Lost", 60000m, -30, false),
        ("Acme Trading — branch rollout", "New", 210000m, 45, false)
    ];

    /// <summary>
    /// Demo activities. DaysFromToday is measured from today so the list always
    /// has a recent entry; LinkKind/LinkName pick the record the activity hangs
    /// off (seeded leads/deals are resolved by name; "customer" means the demo
    /// customer).
    /// </summary>
    private static readonly (string Subject, string TypeName, string? Details, int DaysFromToday, int Hour, bool IsCompleted, string LinkKind, string LinkName)[] Activities =
    [
        ("Intro call with Maria Santos", "Call", "Walked through the renewal options and 2026 pricing.", -12, 10, true, "customer", DemoCustomerCode),
        ("Quarterly review meeting", "Meeting", "Reviewed pipeline health and targets for the next quarter.", -2, 14, false, "lead", "Maria Santos"),
        ("Sent annual contract proposal", "Email", "Emailed the annual contract deck to Acme for review.", -1, 9, false, "opportunity", "Acme Trading — annual contract")
    ];

    /// <summary>
    /// Demo follow-ups. The first is overdue, the last is already done, so the
    /// list shows every status without having to wait for time to pass.
    /// </summary>
    private static readonly (string Notes, int DaysFromToday, bool IsCompleted, string LinkKind, string LinkName)[] FollowUps =
    [
        ("Confirm renewal quantities with Maria.", -3, false, "customer", DemoCustomerCode),
        ("Check whether Carlo has reviewed the starter package quote.", 2, false, "lead", "Carlo Mendoza"),
        ("Nudge Acme about the signed annual contract.", -7, true, "opportunity", "Acme Trading — annual contract")
    ];

    public async Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var demoCustomerId = await db.Customers
            .Where(customer => customer.CustomerCode == DemoCustomerCode)
            .Select(customer => (int?)customer.CustomerID)
            .FirstOrDefaultAsync(cancellationToken);

        await SeedLeadsAsync(db, demoCustomerId, cancellationToken);
        await SeedOpportunitiesAsync(db, demoCustomerId, cancellationToken);

        // Activities and follow-ups point at the records seeded above, so the
        // lookups have to happen after those saves.
        var leads = await db.Leads
            .Select(lead => new { lead.LeadID, lead.LeadName, lead.CustomerID })
            .ToListAsync(cancellationToken);

        var opportunities = await db.Opportunities
            .Select(opportunity => new
            {
                opportunity.OpportunityID,
                opportunity.Name,
                opportunity.CustomerID
            })
            .ToListAsync(cancellationToken);

        // Group first: user-created rows may repeat a name, and a plain
        // ToDictionary would throw on the duplicate key.
        var leadLookup = leads
            .GroupBy(lead => lead.LeadName, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => (Id: group.First().LeadID, CustomerId: group.First().CustomerID),
                StringComparer.OrdinalIgnoreCase);

        var opportunityLookup = opportunities
            .GroupBy(opportunity => opportunity.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                group => group.Key,
                group => (Id: group.First().OpportunityID, CustomerId: (int?)group.First().CustomerID),
                StringComparer.OrdinalIgnoreCase);

        await SeedActivitiesAsync(
            db,
            demoCustomerId,
            leadLookup,
            opportunityLookup,
            cancellationToken);

        await SeedFollowUpsAsync(
            db,
            demoCustomerId,
            leadLookup,
            opportunityLookup,
            cancellationToken);
    }

    private async Task SeedLeadsAsync(
        ApplicationDbContext db,
        int? demoCustomerId,
        CancellationToken cancellationToken)
    {
        var statusIds = await db.LeadStatuses
            .ToDictionaryAsync(status => status.Name, status => status.LeadStatusID, cancellationToken);

        var sourceIds = await db.LeadSources
            .ToDictionaryAsync(source => source.Name, source => source.LeadSourceID, cancellationToken);

        var existingNames = await db.Leads
            .Select(lead => lead.LeadName)
            .ToListAsync(cancellationToken);

        var added = 0;

        foreach (var row in Leads)
        {
            if (existingNames.Contains(row.LeadName, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!statusIds.TryGetValue(row.Status, out var statusId))
            {
                logger.LogWarning(
                    "Skipping demo lead \"{LeadName}\": status \"{Status}\" does not exist.",
                    row.LeadName,
                    row.Status);

                continue;
            }

            int? sourceId = row.Source is not null && sourceIds.TryGetValue(row.Source, out var source)
                ? source
                : null;

            var lead = Lead.Create(
                row.LeadName,
                statusId,
                sourceId,
                row.Email,
                row.Phone,
                row.EstimatedValue,
                row.ForDemoCustomer ? demoCustomerId : null);

            db.Leads.Add(lead);
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        logger.LogInformation("CRM demo seeder added {LeadCount} lead(s).", added);
    }

    private async Task SeedOpportunitiesAsync(
        ApplicationDbContext db,
        int? demoCustomerId,
        CancellationToken cancellationToken)
    {
        var stageIds = await db.OpportunityStages
            .ToDictionaryAsync(stage => stage.Name, stage => stage.OpportunityStageID, cancellationToken);

        var customerIds = await db.Customers
            .OrderBy(customer => customer.CustomerID)
            .Select(customer => customer.CustomerID)
            .ToListAsync(cancellationToken);

        if (customerIds.Count == 0)
        {
            logger.LogInformation("Skipping demo opportunities: no customers exist yet.");
            return;
        }

        var existingNames = await db.Opportunities
            .Select(opportunity => opportunity.Name)
            .ToListAsync(cancellationToken);

        var today = Domain.Common.BusinessTime.Today;
        var added = 0;
        var customerIndex = 0;

        foreach (var row in Opportunities)
        {
            if (existingNames.Contains(row.Name, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!stageIds.TryGetValue(row.Stage, out var stageId))
            {
                logger.LogWarning(
                    "Skipping demo opportunity \"{Name}\": stage \"{Stage}\" does not exist.",
                    row.Name,
                    row.Stage);

                continue;
            }

            var customerId = row.ForDemoCustomer && demoCustomerId.HasValue
                ? demoCustomerId.Value
                : customerIds[customerIndex++ % customerIds.Count];

            var opportunity = Opportunity.Create(
                customerId,
                row.Name,
                stageId,
                row.EstimatedValue,
                today.AddDays(row.DaysToClose));

            db.Opportunities.Add(opportunity);
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        logger.LogInformation("CRM demo seeder added {OpportunityCount} opportunity(ies).", added);
    }

    private async Task SeedActivitiesAsync(
        ApplicationDbContext db,
        int? demoCustomerId,
        IReadOnlyDictionary<string, (int Id, int? CustomerId)> leads,
        IReadOnlyDictionary<string, (int Id, int? CustomerId)> opportunities,
        CancellationToken cancellationToken)
    {
        var typeIds = await db.ActivityTypes
            .ToDictionaryAsync(type => type.Name, type => type.ActivityTypeID, cancellationToken);

        var existingSubjects = await db.Activities
            .Select(activity => activity.Subject)
            .ToListAsync(cancellationToken);

        var today = Domain.Common.BusinessTime.Today;
        var added = 0;

        foreach (var row in Activities)
        {
            if (existingSubjects.Contains(row.Subject, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!typeIds.TryGetValue(row.TypeName, out var typeId))
            {
                logger.LogWarning(
                    "Skipping demo activity \"{Subject}\": type \"{Type}\" does not exist.",
                    row.Subject,
                    row.TypeName);

                continue;
            }

            if (!TryResolveLink(
                    row.LinkKind,
                    row.LinkName,
                    demoCustomerId,
                    leads,
                    opportunities,
                    out var link))
            {
                logger.LogWarning(
                    "Skipping demo activity \"{Subject}\": {LinkKind} \"{LinkName}\" was not found.",
                    row.Subject,
                    row.LinkKind,
                    row.LinkName);

                continue;
            }

            var activity = Activity.Create(
                typeId,
                row.Subject,
                row.Details,
                today.AddDays(row.DaysFromToday).AddHours(row.Hour),
                link.CustomerId,
                link.LeadId,
                link.OpportunityId,
                row.IsCompleted);

            db.Activities.Add(activity);
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        logger.LogInformation("CRM demo seeder added {ActivityCount} activity(ies).", added);
    }

    private async Task SeedFollowUpsAsync(
        ApplicationDbContext db,
        int? demoCustomerId,
        IReadOnlyDictionary<string, (int Id, int? CustomerId)> leads,
        IReadOnlyDictionary<string, (int Id, int? CustomerId)> opportunities,
        CancellationToken cancellationToken)
    {
        var existingNotes = await db.FollowUps
            .Where(followUp => followUp.Notes != null)
            .Select(followUp => followUp.Notes!)
            .ToListAsync(cancellationToken);

        var today = Domain.Common.BusinessTime.Today;
        var added = 0;

        foreach (var row in FollowUps)
        {
            if (existingNotes.Contains(row.Notes, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            if (!TryResolveLink(
                    row.LinkKind,
                    row.LinkName,
                    demoCustomerId,
                    leads,
                    opportunities,
                    out var link))
            {
                logger.LogWarning(
                    "Skipping demo follow-up \"{Notes}\": {LinkKind} \"{LinkName}\" was not found.",
                    row.Notes,
                    row.LinkKind,
                    row.LinkName);

                continue;
            }

            var dueDate = today.AddDays(row.DaysFromToday);

            // Seeded demo data includes already-overdue reminders, which the
            // normal create path rejects.
            var followUp = row.DaysFromToday < 0
                ? FollowUp.CreateHistorical(
                    dueDate,
                    row.Notes,
                    link.CustomerId,
                    link.LeadId,
                    link.OpportunityId)
                : FollowUp.Create(
                    dueDate,
                    row.Notes,
                    link.CustomerId,
                    link.LeadId,
                    link.OpportunityId);

            if (row.IsCompleted)
            {
                // Stamp a plausible completion date instead of "just now", so
                // the demo looks like it has been used for a while.
                followUp.Complete(
                    Domain.Common.BusinessTime.ToUtc(today.AddDays(row.DaysFromToday + 1)));
            }

            db.FollowUps.Add(followUp);
            added++;
        }

        if (added > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        logger.LogInformation("CRM demo seeder added {FollowUpCount} follow-up(s).", added);
    }

    /// <summary>
    /// Turns a demo row's (link kind, record name) pair into the three link ids
    /// an activity or follow-up carries. Returns false when the record it needs
    /// is not there, so the caller can skip instead of inserting a dangling row.
    /// </summary>
    private static bool TryResolveLink(
        string linkKind,
        string linkName,
        int? demoCustomerId,
        IReadOnlyDictionary<string, (int Id, int? CustomerId)> leads,
        IReadOnlyDictionary<string, (int Id, int? CustomerId)> opportunities,
        out (int? CustomerId, int? LeadId, int? OpportunityId) link)
    {
        link = (null, null, null);

        switch (linkKind)
        {
            case "customer" when demoCustomerId.HasValue:
                link = (demoCustomerId, null, null);
                return true;

            case "lead" when leads.TryGetValue(linkName, out var lead):
                // Carry the lead's owner so the row also lands on that profile.
                link = (lead.CustomerId, lead.Id, null);
                return true;

            case "opportunity" when opportunities.TryGetValue(linkName, out var opportunity):
                link = (opportunity.CustomerId, null, opportunity.Id);
                return true;

            default:
                return false;
        }
    }
}
