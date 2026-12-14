using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UserActivityLogger.Entities;
using UserActivityLogger.Extensions;
using Xunit;

namespace UserActivityLogger.UnitTests;

public class ModelMappingTests
{
    [Fact]
    public void AddingADbSetKeepsTheDefaultTableName()
    {
        var options = new DbContextOptionsBuilder().UseSqlite("Data Source=:memory:").Options;
        using var before = new AuditContext(options);
        using var after = new AuditContextWithDbSet(options);

        Assert.Equal("UserActivityLog", before.Model.FindEntityType(typeof(UserActivityLog))!.GetTableName());
        Assert.Equal("UserActivityLog", after.Model.FindEntityType(typeof(UserActivityLog))!.GetTableName());
    }

    [Fact]
    public async Task DbSetCanQueryAuditRowsWrittenBeforeItWasAdded()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder().UseSqlite(connection).Options;

        await using (var original = new AuditContext(options))
        {
            await original.Database.EnsureCreatedAsync();
            original.Add(new UserActivityLog { Event = "Updated example record" });
            await original.SaveChangesAsync();
        }

        await using var updated = new AuditContextWithDbSet(options);
        var entry = await updated.UserActivityLogs.SingleAsync();
        Assert.Equal("Updated example record", entry.Event);
    }

    [Fact]
    public void ConfigureUserActivityLoggerPreservesAnExplicitTableName()
    {
        var options = new DbContextOptionsBuilder().UseSqlite("Data Source=:memory:").Options;
        using var context = new CustomAuditContext(options);

        Assert.Equal("ExistingAuditTable", context.Model.FindEntityType(typeof(UserActivityLog))!.GetTableName());
    }

    private class AuditContext(DbContextOptions options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.ConfigureUserActivityLogger();
        }
    }

    private sealed class AuditContextWithDbSet(DbContextOptions options) : AuditContext(options)
    {
        public DbSet<UserActivityLog> UserActivityLogs => Set<UserActivityLog>();
    }

    private sealed class CustomAuditContext(DbContextOptions options) : AuditContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<UserActivityLog>().ToTable("ExistingAuditTable");
            base.OnModelCreating(modelBuilder);
        }
    }
}
