using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;

namespace MyERP.Infrastructure.Seeding;

/// <summary>
/// Gives the CRM pipeline something to look at on a fresh database: a few
/// leads across the status chips, one of them captured for a demo customer so
/// the profile's Leads tab has a row. Safe to run repeatedly — a lead is only
/// added when its name is not there yet.
/// </summary>
public sealed class CrmDemoSeeder(ILogger<CrmDemoSeeder> logger) : ISeeder
{
    public string Feature => SeederFeatures.CrmDemo;

    public int Order => 50;

    /// <summary>The customer the demo leads were captured for, when it exists.</summary>
    private const string DemoCustomerCode = "CUST-DEMO-001";

    private static readonly (string LeadName, string Status, string? Source, string? Email, string? Phone, decimal? EstimatedValue, bool ForDemoCustomer)[] Leads =
    [
        ("Maria Santos", "Qualified", "Referral", "maria.santos@example.com", "0917-000-0001", 25000m, true),
        ("Acme Trading", "New", "Website", "hello@acmetrading.example", "0917-100-0001", 150000m, false),
        ("Carlo Mendoza", "Contacted", "Social Media", null, "0917-100-0002", 28000m, false),
        ("Bayanihan Foods", "Lost", "Walk-in", null, "0917-100-0003", null, false)
    ];

    public async Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var statusIds = await db.LeadStatuses
            .ToDictionaryAsync(status => status.Name, status => status.LeadStatusID, cancellationToken);

        var sourceIds = await db.LeadSources
            .ToDictionaryAsync(source => source.Name, source => source.LeadSourceID, cancellationToken);

        var existingNames = await db.Leads
            .Select(lead => lead.LeadName)
            .ToListAsync(cancellationToken);

        var demoCustomerId = await db.Customers
            .Where(customer => customer.CustomerCode == DemoCustomerCode)
            .Select(customer => (int?)customer.CustomerID)
            .FirstOrDefaultAsync(cancellationToken);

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
}
