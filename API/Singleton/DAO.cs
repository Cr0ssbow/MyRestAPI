using MyRestAPI.Common;
using MyRestAPI.Common.DB.IDBUnits;
using MyRestAPI.Drivers.MariaDB;
using MyRestAPI.Drivers.SQLite;

namespace MyRestAPI.API.Singleton;

public sealed class DAO
{
    private static readonly Lazy<IDatabase> _instance = new(CreateDatabase);

    public static IDatabase Instance => _instance.Value;

    private DAO() { }

    private static IDatabase CreateDatabase()
    {
        IConfiguration config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        string? dbType = config["DBType"];
        if (string.IsNullOrWhiteSpace(dbType))
        {
            throw new InvalidOperationException("В конфигурации (appsettings.json) не указан параметр DBType.");
        }

        DBConfig dbConfig = config.GetSection($"DBConfig:{dbType}").Get<DBConfig>() ?? new DBConfig();

        return dbType.Trim().ToLowerInvariant() switch
        {
            "sqlite" => new SqliteDatabase(dbConfig),
            "mariadb" => new MariaDbDatabase(dbConfig),
            _ => throw new InvalidOperationException($"Неподдерживаемый тип БД: {dbType}")
        };
    }
}
