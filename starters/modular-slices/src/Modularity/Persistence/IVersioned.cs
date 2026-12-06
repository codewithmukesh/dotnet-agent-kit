namespace ModularSlices.Modularity.Persistence;

/// <summary>
/// Optimistic concurrency: mapped to a SQL Server rowversion column, so a lost race throws
/// DbUpdateConcurrencyException (409). ulong instead of byte[] keeps it comparable and easy to put in an ETag.
/// </summary>
public interface IVersioned
{
    ulong Version { get; }
}
