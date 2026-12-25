using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.ValueObjects;
using MyERP.Infrastructure.Persistence;
using MyERP.IntegrationTests.Infrastructure;
using MyERP.IntegrationTests.Phase10;
using Xunit.Sdk;

namespace MyERP.IntegrationTests.Phase12;

/// <summary>
/// Shared helpers for the Phase 12 Reports page, semantics, and CSV export tests.
/// </summary>
public abstract class Phase12TestBase : Phase10TestBase
{
    private static readonly Regex StatCardRegex = new(
        "<div class=\"stat-card__value\">\\s*(?<value>.*?)\\s*</div>\\s*" +
        "<div class=\"stat-card__label\">\\s*(?<label>.*?)\\s*</div>",
        RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex TagRegex = new(
        "<[^>]+>",
        RegexOptions.Compiled);

    private static readonly Regex DateInputRegex = new(
        "<input[^>]*id=\"(?<id>fromDate|toDate)\"[^>]*value=\"(?<value>[^\"]+)\"",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    protected Phase12TestBase(MyERPWebFactory factory) : base(factory)
    {
    }

    protected static string Decode(string html) => WebUtility.HtmlDecode(html);

    protected static string CollapseWhitespace(string text)
        => Regex.Replace(text, "\\s+", " ").Trim();

    protected static (string From, string To) DateRangeInputs(string html)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match match in DateInputRegex.Matches(html))
        {
            values[match.Groups["id"].Value] = match.Groups["value"].Value;
        }

        Assert.True(values.ContainsKey("fromDate"), "The report did not render the fromDate input.");
        Assert.True(values.ContainsKey("toDate"), "The report did not render the toDate input.");
        return (values["fromDate"], values["toDate"]);
    }

    /// <summary>Reads a stat-card value by a substring of its label.</summary>
    protected static string StatValue(string html, string labelContains)
    {
        var decoded = Decode(html);

        foreach (Match match in StatCardRegex.Matches(decoded))
        {
            var label = CollapseWhitespace(TagRegex.Replace(match.Groups["label"].Value, string.Empty));
            if (label.Contains(labelContains, StringComparison.OrdinalIgnoreCase))
            {
                var value = TagRegex.Replace(match.Groups["value"].Value, string.Empty);
                return CollapseWhitespace(WebUtility.HtmlDecode(value));
            }
        }

        throw new XunitException($"No stat card with label containing \"{labelContains}\" was found.");
    }

    protected static DateTime LocalNoonToUtc(DateTime localDate)
        => DateTime.SpecifyKind(localDate.Date.AddHours(12), DateTimeKind.Local).ToUniversalTime();

    protected static void SetSaleDate(ApplicationDbContext db, Sale sale, DateTime utc)
        => db.Entry(sale).Property(s => s.SaleDate).CurrentValue = utc;

    protected static void SetReturnDate(ApplicationDbContext db, SaleReturn saleReturn, DateTime utc)
        => db.Entry(saleReturn).Property(r => r.ReturnDate).CurrentValue = utc;

    protected static void SetCustomerCreatedAt(ApplicationDbContext db, Customer customer, DateTime utc)
        => db.Entry(customer).Property(c => c.CreatedAt).CurrentValue = utc;

    protected static void SetLeadCreatedAt(ApplicationDbContext db, Lead lead, DateTime utc)
        => db.Entry(lead).Property(l => l.CreatedAt).CurrentValue = utc;

    protected static void SetOpportunityCreatedAt(ApplicationDbContext db, Opportunity opportunity, DateTime utc)
        => db.Entry(opportunity).Property(o => o.CreatedAt).CurrentValue = utc;

    protected async Task ClearAuditLogAsync()
    {
        Db.ChangeTracker.Clear();
        Db.AuditLogs.RemoveRange(await Db.AuditLogs.ToListAsync());
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    protected async Task<List<AuditLog>> AuditLogsAsync()
    {
        Db.ChangeTracker.Clear();
        return await Db.AuditLogs.AsNoTracking().OrderBy(entry => entry.AuditLogID).ToListAsync();
    }

    protected async Task<(HttpResponseMessage Response, byte[] Bytes, string Body)> GetExportAsync(
        string path)
    {
        var response = await Client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);

        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.True(bytes.Length >= 3, "The CSV export was empty.");
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);

        return (response, bytes, Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3));
    }

    protected static string ExportFileName(HttpResponseMessage response)
    {
        var disposition = response.Content.Headers.ContentDisposition;
        Assert.NotNull(disposition);
        var fileName = disposition!.FileNameStar ?? disposition.FileName ?? string.Empty;
        return fileName.Trim('"');
    }

    protected async Task<int> ProductIdAsync(string sku)
    {
        Db.ChangeTracker.Clear();
        return await Db.Products
            .Where(product => product.SKU == sku)
            .Select(product => product.ProductID)
            .SingleAsync();
    }

    protected async Task<Product> ProductAsync(string sku)
    {
        Db.ChangeTracker.Clear();
        return await Db.Products.SingleAsync(product => product.SKU == sku);
    }

    protected async Task<int> CustomerIdAsync(string code)
    {
        Db.ChangeTracker.Clear();
        return await Db.Customers
            .Where(customer => customer.CustomerCode == code)
            .Select(customer => customer.CustomerID)
            .SingleAsync();
    }

    protected async Task<int> LeadStatusIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.LeadStatuses
            .Where(status => status.Name == name)
            .Select(status => status.LeadStatusID)
            .SingleAsync();
    }

    protected async Task<int> LeadSourceIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.LeadSources
            .Where(source => source.Name == name)
            .Select(source => source.LeadSourceID)
            .SingleAsync();
    }

    protected async Task<int> OpportunityStageIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.OpportunityStages
            .Where(stage => stage.Name == name)
            .Select(stage => stage.OpportunityStageID)
            .SingleAsync();
    }

    protected async Task<int> ActivityTypeIdAsync(string name)
    {
        Db.ChangeTracker.Clear();
        return await Db.ActivityTypes
            .Where(type => type.Name == name)
            .Select(type => type.ActivityTypeID)
            .SingleAsync();
    }

    protected async Task<string> AdminUserIdAsync()
    {
        Db.ChangeTracker.Clear();
        return await Db.Users
            .Where(user => user.Email == MyERPWebFactory.AdminEmail)
            .Select(user => user.Id)
            .SingleAsync();
    }

    protected static (DateTime FromUtc, DateTime ToUtc) PeriodUtc(
        DateTime from,
        DateTime to) => ReportPeriod.UtcRange(from, to);
}
