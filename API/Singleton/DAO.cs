using MyRestAPI.Common;
using MyRestAPI.Common.DB.IDBUnits;
using MyRestAPI.Drivers.MariaDB;
using MyRestAPI.Drivers.SQLite;

namespace MyRestAPI.API.Singleton;

// Потокобезопасный синглтон для инициализации и хранения единого экземпляра БД (IDatabase)
public sealed class DAO
{
    // Ленивая инициализация: экземпляр БД создаётся один раз при первом обращении к DAO.Instance
    private static readonly Lazy<IDatabase> _instance = new(CreateDatabase);

    // Точка доступа к активному драйверу БД для DI и компонентов API
    public static IDatabase Instance => _instance.Value;

    // Закрытый конструктор запрещает создание экземпляров DAO извне
    private DAO() { }

    // Читает Config.json рядом с собранным API и создаёт драйвер выбранной СУБД
    private static IDatabase CreateDatabase()
    {
        // Загружаем Config.json из папки со сборкой (AppContext.BaseDirectory)
        IConfiguration config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("Config.json", optional: false, reloadOnChange: false)
            .Build();

        // Определяем тип БД (SQLite или MariaDB) из корневого параметра DBType
        string? dbType = config["DBType"];
        if (string.IsNullOrWhiteSpace(dbType))
        {
            throw new InvalidOperationException("В конфигурации (Config.json) не указан параметр DBType.");
        }

        // Извлекаем секцию DBConfig:<DBType> и привязываем её поля к объекту DBConfig
        string normalizedDbType = dbType.Trim();
        DBConfig dbConfig = config.GetSection($"DBConfig:{normalizedDbType}").Get<DBConfig>() ?? new DBConfig();

        // Выбираем реализацию IDatabase в зависимости от указанного типа БД
        return normalizedDbType.ToLowerInvariant() switch
        {
            "sqlite" => CreateSqliteDatabase(dbConfig),
            "mariadb" => CreateMariaDbDatabase(dbConfig),
            _ => throw new InvalidOperationException($"Неподдерживаемый тип БД: {dbType}")
        };
    }

    // Проверяет путь к файлу БД и инициализирует драйвер SQLite
    private static SqliteDatabase CreateSqliteDatabase(DBConfig dbConfig)
    {
        if (string.IsNullOrWhiteSpace(dbConfig.FilePath) && string.IsNullOrWhiteSpace(dbConfig.Database))
        {
            throw new InvalidOperationException("В конфигурации (Config.json) не указан путь к файлу SQLite (DBConfig:SQLite:FilePath).");
        }

        return new SqliteDatabase(dbConfig);
    }

    // Проверяет параметры подключения и инициализирует драйвер MariaDB
    private static MariaDbDatabase CreateMariaDbDatabase(DBConfig dbConfig)
    {
        if (string.IsNullOrWhiteSpace(dbConfig.IpAddress))
        {
            throw new InvalidOperationException("В конфигурации (Config.json) не указан IP-адрес MariaDB (DBConfig:MariaDB:IpAddress).");
        }

        if (string.IsNullOrWhiteSpace(dbConfig.Database))
        {
            throw new InvalidOperationException("В конфигурации (Config.json) не указано имя базы данных MariaDB (DBConfig:MariaDB:Database).");
        }

        return new MariaDbDatabase(dbConfig);
    }
}
