namespace DotWatch.Storage.Relational;

public sealed class RelationalStorageOptions
{
    public DatabaseType DatabaseType { get; set; } = DatabaseType.Sqlite;
    public required string ConnectionString { get; set; }
    public int RetentionDays { get; set; } = 7;
    public int BatchSize { get; set; } = 100;
    public TimeSpan FlushInterval { get; set; } = TimeSpan.FromSeconds(10);
}

public enum DatabaseType
{
    Sqlite,
    PostgreSql,
    SqlServer
}
