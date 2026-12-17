using MySqlConnector;
using MyRestAPI.Common;

namespace MyRestAPI.Drivers.MariaDB;

class DAO
{
    private static DAO? _instance;

    private string connectionString;

    // Создаёт единственный экземпляр DAO. Вызывается один раз при запуске.
    public static void Initialize(DBConfig config)
    {
        _instance = new DAO(config);
    }

    // Возвращает единственный экземпляр DAO.
    public static DAO Instance
    {
        get
        {
            if (_instance == null)
            {
                throw new Exception("DAO не инициализирован. Сначала вызовите DAO.Initialize()");
            }
            return _instance;
        }
    }

    // Собирает строку подключения из настроек. База данных уже должна существовать.
    private DAO(DBConfig config)
    {
        if (config.Port.HasValue && (config.Port.Value < 1 || config.Port.Value > 65535))
        {
            throw new ArgumentOutOfRangeException(nameof(config), $"Некорректный порт MariaDB: {config.Port.Value}. Допустимый диапазон: 1–65535.");
        }

        var connectionBuilder = new MySqlConnectionStringBuilder
        {
            Server = config.IpAddress,
            Database = config.Database,
            UserID = config.UserName,
            Password = config.Password,
            CharacterSet = "utf8mb4"
        };

        if (config.Port.HasValue)
        {
            connectionBuilder.Port = (uint)config.Port.Value;
        }

        connectionString = connectionBuilder.ConnectionString;
    }

    // Создаёт команду с текстом запроса и параметрами.
    private MySqlCommand CreateCommand(MySqlConnection dbConnection, string sqlQuery, List<MySqlParameter>? sqlParameters = null)
    {
        MySqlCommand command = dbConnection.CreateCommand();
        command.CommandText = sqlQuery;

        if (sqlParameters != null)
        {
            foreach (MySqlParameter parameter in sqlParameters)
            {
                command.Parameters.Add(parameter);
            }
        }

        return command;
    }

    // Выполняет SELECT и возвращает список объектов.
    // Функция rowToObject превращает одну строку из БД в один объект.
    public List<T> GetList<T>(string sqlQuery, Func<MySqlDataReader, T> rowToObject, List<MySqlParameter>? sqlParameters = null)
    {
        var resultList = new List<T>();

        using (var dbConnection = new MySqlConnection(connectionString))
        {
            dbConnection.Open();
            using (var command = CreateCommand(dbConnection, sqlQuery, sqlParameters))
            using (var rows = command.ExecuteReader())
            {
                while (rows.Read())
                {
                    resultList.Add(rowToObject(rows));
                }
            }
        }

        return resultList;
    }

    // Выполняет SELECT и возвращает первую строку как объект (класс) или null, если строк нет.
    public T? GetObject<T>(string sqlQuery, Func<MySqlDataReader, T> rowToObject, List<MySqlParameter>? sqlParameters = null) where T : class
    {
        using (var dbConnection = new MySqlConnection(connectionString))
        {
            dbConnection.Open();
            using (var command = CreateCommand(dbConnection, sqlQuery, sqlParameters))
            using (var rows = command.ExecuteReader())
            {
                if (rows.Read())
                {
                    return rowToObject(rows);
                }
            }
        }

        return null;
    }

    // Выполняет запрос и возвращает одно значение (число, дату и т.д.) или null.
    public T? GetValue<T>(string sqlQuery, List<MySqlParameter>? sqlParameters = null) where T : struct
    {
        object? valueFromDb;

        using (var dbConnection = new MySqlConnection(connectionString))
        {
            dbConnection.Open();
            using (var command = CreateCommand(dbConnection, sqlQuery, sqlParameters))
            {
                valueFromDb = command.ExecuteScalar();
            }
        }

        if (valueFromDb != null && valueFromDb != DBNull.Value)
        {
            return (T)Convert.ChangeType(valueFromDb, typeof(T));
        }

        return null;
    }

    // Выполняет INSERT, UPDATE, DELETE, CREATE TABLE и другие запросы без результата.
    public void ExecuteCommand(string sqlQuery, List<MySqlParameter>? sqlParameters = null)
    {
        using (var dbConnection = new MySqlConnection(connectionString))
        {
            dbConnection.Open();
            using (var command = CreateCommand(dbConnection, sqlQuery, sqlParameters))
            {
                command.ExecuteNonQuery();
            }
        }
    }
}