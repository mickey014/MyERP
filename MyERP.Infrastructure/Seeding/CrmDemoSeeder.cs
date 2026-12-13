using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Seeding;

/// <summary>
/// Gives the CRM pipeline something to look at on a fresh database: a few
/// leads across the status chips (one captured for a demo customer so the
/// profile's Leads tab has a row) and a few deals across the opportunity
/// board. Safe to run repeatedly — a row is only added when its name is not
/// there yet.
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

    public async Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var demoCustomerId = await db.Customers
            .Where(customer => customer.CustomerCode == DemoCustomerCode)
            .Select(customer => (int?)customer.CustomerID)
            .FirstOrDefaultAsync(cancellationToken);

        await SeedLeadsAsync(db, demoCustomerId, cancellationToken);
        await SeedOpportunitiesAsync(db, demoCustomerId, cancellationToken);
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

        var today = DateTime.UtcNow.Date;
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
}
