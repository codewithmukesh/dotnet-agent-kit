namespace ModularSlices.Modularity.Events;

/// <summary>Maps the outbox and inbox tables into every module's schema (called from ModuleDbContext).</summary>
internal static class OutboxTables
{
    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OutboxMessage>(outbox =>
        {
            outbox.ToTable("OutboxMessages");
            outbox.Property(m => m.Type).HasMaxLength(300);
            outbox.Property(m => m.Payload);   // nvarchar(max): works on every SQL Server version
            outbox.Property(m => m.LastError).HasMaxLength(2000);
            // The dispatcher's query: pending and due, oldest first.
            outbox.HasIndex(m => m.NextAttemptAt).HasFilter("[ProcessedAt] IS NULL AND [FailedAt] IS NULL");
        });

        modelBuilder.Entity<InboxMessage>(inbox =>
        {
            inbox.ToTable("InboxMessages");
            inbox.HasKey(m => new { m.EventId, m.Consumer });
            inbox.Property(m => m.Consumer).HasMaxLength(300);
        });
    }
}
