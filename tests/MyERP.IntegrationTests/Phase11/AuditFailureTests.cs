using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MyERP.Domain.Entities;
using MyERP.Infrastructure.Persistence;
using MyERP.Infrastructure.Persistence.Auditing;

namespace MyERP.IntegrationTests.Phase11;

/// <summary>
/// Phase 11: auditing is best-effort. An unavailable audit store must never
/// roll back or fail the operation that was being audited.
/// </summary>
public class AuditFailureTests
{
    private static DbContextOptions<ApplicationDbContext> Options(
        string databaseName,
        params IInterceptor[] interceptors)
    {
        var builder = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName);
        if (interceptors.Length > 0)
        {
            builder.AddInterceptors(interceptors);
        }

        return builder.Options;
    }

    [Fact]
    public async Task Automatic_Audit_Failure_Does_Not_Break_The_Business_Save()
    {
        var interceptor = new AuditSaveChangesInterceptor(
            new FailingScopeFactory(),
            new HttpContextAccessor(),
            NullLogger<AuditSaveChangesInterceptor>.Instance);
        await using var db = new ApplicationDbContext(
            Options($"audit-failure-auto-{Guid.NewGuid():N}", interceptor));

        db.Categories.Add(Category.Create("Still Saved", null));

        var saved = await db.SaveChangesAsync();

        Assert.Equal(1, saved);
        Assert.Equal(1, await db.Categories.CountAsync());
        Assert.Empty(await db.AuditLogs.ToListAsync());
    }

    [Fact]
    public async Task AuditLogWriter_Swallows_Store_Failure_And_Detaches_The_Entry()
    {
        await using var db = new ApplicationDbContext(
            Options($"audit-failure-writer-{Guid.NewGuid():N}", new ThrowingSaveChangesInterceptor()));
        var writer = new AuditLogWriter(db, NullLogger<AuditLogWriter>.Instance);
        var entry = AuditLog.Record("u1", "tester", "Created Category", "Category", "1", null, null);

        await writer.WriteManyAsync([entry]);

        Assert.Equal(EntityState.Detached, db.Entry(entry).State);
    }

    [Fact]
    public async Task AuditTrail_Explicit_Event_Swallows_Store_Failure()
    {
        await using var db = new ApplicationDbContext(
            Options($"audit-failure-trail-{Guid.NewGuid():N}", new ThrowingSaveChangesInterceptor()));
        var writer = new AuditLogWriter(db, NullLogger<AuditLogWriter>.Instance);
        var trail = new AuditTrail(
            writer,
            new HttpContextAccessor(),
            NullLogger<AuditTrail>.Instance);

        await trail.LogAsync("Signed in", "User", "u1", newValues: new { Email = "a@example.com" });

        Assert.Empty(await db.AuditLogs.ToListAsync());
    }

    private sealed class FailingScopeFactory : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => new FailingScope();

        private sealed class FailingScope : IServiceScope
        {
            public IServiceProvider ServiceProvider { get; } = new EmptyProvider();

            public void Dispose()
            {
            }
        }

        private sealed class EmptyProvider : IServiceProvider
        {
            public object? GetService(Type serviceType) => null;
        }
    }

    private sealed class ThrowingSaveChangesInterceptor : SaveChangesInterceptor
    {
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Audit database is unavailable.");

        public override InterceptionResult<int> SavingChanges(
            DbContextEventData eventData,
            InterceptionResult<int> result)
            => throw new InvalidOperationException("Audit database is unavailable.");
    }
}
