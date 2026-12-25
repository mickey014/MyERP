using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using MyERP.Domain.Entities;
using MyERP.Domain.Security;
using MyERP.IntegrationTests.Infrastructure;
using MyERP.IntegrationTests.Phase10;

namespace MyERP.IntegrationTests.Phase11;

/// <summary>Phase 11: the Admin-only Audit log page and its filters.</summary>
public class AuditLogPageTests : Phase10TestBase
{
    public AuditLogPageTests(MyERPWebFactory factory) : base(factory)
    {
    }

    private async Task ClearAuditLogAsync()
    {
        Db.ChangeTracker.Clear();
        Db.AuditLogs.RemoveRange(await Db.AuditLogs.ToListAsync());
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    private async Task<List<AuditLog>> AuditLogsAsync(string? entityName = null)
    {
        Db.ChangeTracker.Clear();
        var query = Db.AuditLogs.AsNoTracking();
        if (entityName is not null)
        {
            query = query.Where(entry => entry.EntityName == entityName);
        }

        return await query.OrderBy(entry => entry.AuditLogID).ToListAsync();
    }

    [Fact]
    public async Task AuditLog_Requires_Administrator()
    {
        var anonymous = await AnonymousClient.GetAsync("/Admin/AuditLog");
        AssertRedirectsToLogin(anonymous);

        using var cashier = await SignInAsAsync(AppRoles.Cashier, "audit-cashier");
        var denied = await cashier.GetAsync("/Admin/AuditLog");
        AssertRedirectsToAccessDenied(denied);

        var (status, html) = await GetHtmlAsync("/Admin/AuditLog");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Audit log", html);
        Assert.Contains("Who changed what", html);
    }

    [Fact]
    public async Task AuditLog_Shows_The_SignIn_That_Started_The_Session()
    {
        var (status, html) = await GetHtmlAsync("/Admin/AuditLog");

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Signed in", html);
        Assert.Contains(MyERPWebFactory.AdminEmail, html);
    }

    [Fact]
    public async Task AuditLog_Filters_By_Search_Entity_And_Local_Date_Range()
    {
        await ClearAuditLogAsync();

        var today = DateTime.Now.Date;
        DateTime LocalNoonToUtc(DateTime day) =>
            DateTime.SpecifyKind(day.Date.AddHours(12), DateTimeKind.Local).ToUniversalTime();

        Db.AuditLogs.AddRange(
            AuditLog.Record(
                "u1", "alice@example.com", "Created Category", "Category", "1",
                null, "{\"Name\":\"Frozen\"}", DateTime.UtcNow),
            AuditLog.Record(
                "u2", "bob@example.com", "Updated Category", "Category", "2",
                "{\"Name\":\"OldNameValue\"}", "{\"Name\":\"NewNameValue\"}",
                LocalNoonToUtc(today.AddDays(-2))),
            AuditLog.Record(
                "u1", "alice@example.com", "Voided Sale", "Sale", "3",
                null, null, LocalNoonToUtc(today.AddDays(-10))));
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        var (searchStatus, searchHtml) = await GetHtmlAsync("/Admin/AuditLog?search=alice");
        Assert.Equal(HttpStatusCode.OK, searchStatus);
        Assert.Contains("Created Category", searchHtml);
        Assert.Contains("Voided Sale", searchHtml);
        Assert.DoesNotContain("Updated Category", searchHtml);

        var (entityStatus, entityHtml) = await GetHtmlAsync("/Admin/AuditLog?entityName=Category");
        Assert.Equal(HttpStatusCode.OK, entityStatus);
        Assert.Contains("Created Category", entityHtml);
        Assert.Contains("Updated Category", entityHtml);
        Assert.DoesNotContain("Voided Sale", entityHtml);

        var from = today.AddDays(-1).ToString("yyyy-MM-dd");
        var to = today.ToString("yyyy-MM-dd");
        var (todayStatus, todayHtml) = await GetHtmlAsync(
            $"/Admin/AuditLog?fromDate={from}&toDate={to}");
        Assert.Equal(HttpStatusCode.OK, todayStatus);
        Assert.Contains("Created Category", todayHtml);
        Assert.DoesNotContain("Updated Category", todayHtml);
        Assert.DoesNotContain("Voided Sale", todayHtml);

        var yesterdayFrom = today.AddDays(-3).ToString("yyyy-MM-dd");
        var yesterdayTo = today.AddDays(-1).ToString("yyyy-MM-dd");
        var (rangeStatus, rangeHtml) = await GetHtmlAsync(
            $"/Admin/AuditLog?fromDate={yesterdayFrom}&toDate={yesterdayTo}");
        Assert.Equal(HttpStatusCode.OK, rangeStatus);
        Assert.Contains("Updated Category", rangeHtml);
        Assert.DoesNotContain("Created Category", rangeHtml);
        Assert.DoesNotContain("Voided Sale", rangeHtml);

        // The detail rows show both the before and after values.
        Assert.Contains("OldNameValue", rangeHtml);
        Assert.Contains("NewNameValue", rangeHtml);
        Assert.Contains("bob@example.com", rangeHtml);
    }

    [Fact]
    public async Task AuditLog_Paginates_Fifty_Entries_Per_Page()
    {
        await ClearAuditLogAsync();
        var start = DateTime.UtcNow.AddHours(-1);

        for (var i = 1; i <= 55; i++)
        {
            Db.AuditLogs.Add(AuditLog.Record(
                "u1", "tester@example.com", $"Entry {i:00}", "Category", i.ToString(),
                null, null, start.AddSeconds(i)));
        }

        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();

        var (firstStatus, firstHtml) = await GetHtmlAsync("/Admin/AuditLog");
        Assert.Equal(HttpStatusCode.OK, firstStatus);
        Assert.Contains("55 entries", firstHtml);
        Assert.Contains("page 1 of 2", firstHtml);
        Assert.Contains("Entry 55", firstHtml);
        Assert.DoesNotContain("Entry 01", firstHtml);

        var (secondStatus, secondHtml) = await GetHtmlAsync("/Admin/AuditLog?page=2");
        Assert.Equal(HttpStatusCode.OK, secondStatus);
        Assert.Contains("page 2 of 2", secondHtml);
        Assert.Contains("Entry 01", secondHtml);
        Assert.DoesNotContain("Entry 55", secondHtml);
    }

    [Fact]
    public async Task Category_Changes_Appear_On_The_Page_With_Actor_And_Field_Diffs()
    {
        await ClearAuditLogAsync();
        var name = $"Audit Page {Guid.NewGuid():N}";
        var token = await GetAntiforgeryTokenAsync("/POS/Categories/Create");

        var created = await PostFormAsync(
            "/POS/Categories/Create", token,
            ("IdempotencyKey", Guid.NewGuid().ToString()),
            ("Name", name),
            ("Description", "Before edit"));
        Assert.Equal(HttpStatusCode.Redirect, created.StatusCode);

        Db.ChangeTracker.Clear();
        var category = await Db.Categories.SingleAsync(c => c.Name == name);

        var edited = await PostFormAsync(
            $"/POS/Categories/Edit/{category.CategoryID}", token,
            ("Name", name),
            ("Description", "After edit"));
        Assert.Equal(HttpStatusCode.Redirect, edited.StatusCode);

        var deactivated = await PostFormAsync($"/POS/Categories/Deactivate/{category.CategoryID}", token);
        Assert.Equal(HttpStatusCode.Redirect, deactivated.StatusCode);

        var reactivated = await PostFormAsync($"/POS/Categories/Activate/{category.CategoryID}", token);
        Assert.Equal(HttpStatusCode.Redirect, reactivated.StatusCode);

        var entries = await AuditLogsAsync("Category");
        var mine = entries.Where(entry => entry.EntityID == category.CategoryID.ToString()).ToList();

        Assert.Equal(
            ["Created Category", "Updated Category", "Deactivated Category", "Reactivated Category"],
            mine.Select(entry => entry.Action).ToArray());
        Assert.All(mine, entry => Assert.Equal(MyERPWebFactory.AdminEmail, entry.UserName));
        Assert.Contains("Before edit", mine[0].NewValues);
        Assert.Contains("\"Description\":\"Before edit\"", mine[1].OldValues);
        Assert.Contains("\"Description\":\"After edit\"", mine[1].NewValues);

        var (status, html) = await GetHtmlAsync($"/Admin/AuditLog?search={category.CategoryID}");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains("Created Category", html);
        Assert.Contains("Updated Category", html);
        Assert.Contains("Deactivated Category", html);
        Assert.Contains("Reactivated Category", html);
        Assert.Contains("Before edit", html);
        Assert.Contains("After edit", html);
    }

    private static readonly Regex IdempotencyKeyRegex = new(
        "name=\"IdempotencyKey\" value=\"(?<key>[^\"]+)\"",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    [Fact]
    public async Task Replayed_Idempotent_Create_Does_Not_Duplicate_The_Audit_Entry()
    {
        await ClearAuditLogAsync();
        var name = $"Audit Replay {Guid.NewGuid():N}";
        var (_, formHtml) = await GetHtmlAsync("/POS/Categories/Create");
        var token = ExtractAntiforgeryToken(formHtml);
        var key = IdempotencyKeyRegex.Match(formHtml).Groups["key"].Value;

        var fields = new (string, string?)[]
        {
            ("IdempotencyKey", key),
            ("Name", name),
            ("Description", "Replay once.")
        };

        var first = await PostFormAsync("/POS/Categories/Create", token, fields);
        var second = await PostFormAsync("/POS/Categories/Create", token, fields);

        Assert.Equal(HttpStatusCode.Redirect, first.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, second.StatusCode);

        Db.ChangeTracker.Clear();
        var category = await Db.Categories.SingleAsync(c => c.Name == name);
        var entries = await AuditLogsAsync("Category");

        Assert.Single(entries, entry =>
            entry.Action == "Created Category"
            && entry.EntityID == category.CategoryID.ToString());
    }
}
