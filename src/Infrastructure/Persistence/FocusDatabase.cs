using Microsoft.Data.Sqlite;

namespace LittleHours.Infrastructure.Persistence;

public static class FocusDatabase
{
    public static string GetDefaultDatabasePath()
    {
        var localAppData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(localAppData))
        {
            throw new InvalidOperationException(
                "Local application data directory is unavailable.");
        }

        var directory = Path.Combine(localAppData, "LittleHours");

        Directory.CreateDirectory(directory);

        return Path.Combine(directory, "little-hours.db");
    }

    public static string GetDefaultConnectionString()
    {
        return new SqliteConnectionStringBuilder
        {
            DataSource = GetDefaultDatabasePath(),
            ForeignKeys = true
        }.ToString();
    }
}
