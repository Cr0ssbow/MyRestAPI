using Microsoft.Data.Sqlite;
using MyRestAPI.Common;

namespace MyRestAPI.Drivers.SQLite;

class DAO
{
    private static DAO? _instance;

    private SqliteConnection dbConnection;
    private Mutex dbMutex;

    // Создаёт единственный экземпляр DAO. Вызывается один раз при запуске. Singleton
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

    // Путь к файлу БД берётся из config.FilePath (с запасным вариантом config.Database).
    private DAO(DBConfig config)
    {
        string dataSource = !string.IsNullOrWhiteSpace(config.FilePath)
            ? config.FilePath
            : config.Database ?? string.Empty;

        var connectionBuilder = new SqliteConnectionStringBuilder
        {
            DataSource = dataSource,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true
        };

        dbConnection = new SqliteConnection(connectionBuilder.ConnectionString);
        dbMutex = new Mutex();
    }

    // Создаёт команду с текстом запроса и параметрами.
    private SqliteCommand CreateCommand(string sqlQuery, List<SqliteParameter>? sqlParameters = null)
    {
        SqliteCommand command = dbConnection.CreateCommand();
        command.CommandText = sqlQuery;

        if (sqlParameters != null)
        {
            foreach (SqliteParameter parameter in sqlParameters)
            {
                command.Parameters.Add(parameter);
            }
        }

        return command;
    }

    // Выполняет SELECT и возвращает список объектов.
    // Функция rowToObject превращает одну строку из БД в один объект.
    public List<T> GetList<T>(string sqlQuery, Func<SqliteDataReader, T> rowToObject, List<SqliteParameter>? sqlParameters = null)
    {
        var resultList = new List<T>();
        using SqliteCommand command = CreateCommand(sqlQuery, sqlParameters);

        dbMutex.WaitOne();
        try
        {
            dbConnection.Open();
            using (var rows = command.ExecuteReader())
            {
                while (rows.Read())
                {
                    resultList.Add(rowToObject(rows));
                }
            }
        }
        finally
        {
            dbConnection.Close();
            dbMutex.ReleaseMutex();
        }

        return resultList;
    }

    // Выполняет SELECT и возвращает первую строку как объект (класс) или null, если строк нет.
    public T? GetObject<T>(string sqlQuery, Func<SqliteDataReader, T> rowToObject, List<SqliteParameter>? sqlParameters = null) where T : class
    {
        using SqliteCommand command = CreateCommand(sqlQuery, sqlParameters);

        dbMutex.WaitOne();
        try
        {
            dbConnection.Open();
            using (var rows = command.ExecuteReader())
            {
                if (rows.Read())
                {
                    return rowToObject(rows);
                }
            }
        }
        finally
        {
            dbConnection.Close();
            dbMutex.ReleaseMutex();
        }

        return null;
    }

    // Выполняет запрос и возвращает одно значение (число, дату и т.д.) или null.
    public T? GetValue<T>(string sqlQuery, List<SqliteParameter>? sqlParameters = null) where T : struct
    {
        T? resultValue = null;
        object? valueFromDb = null;
        using SqliteCommand command = CreateCommand(sqlQuery, sqlParameters);

        dbMutex.WaitOne();
        try
        {
            dbConnection.Open();
            valueFromDb = command.ExecuteScalar();
        }
        finally
        {
            dbConnection.Close();
            dbMutex.ReleaseMutex();
        }

        if (valueFromDb != null && valueFromDb != DBNull.Value)
        {
            resultValue = (T)Convert.ChangeType(valueFromDb, typeof(T));
        }

        return resultValue;
    }

    // Выполняет INSERT, UPDATE, DELETE, CREATE TABLE и другие запросы без результата.
    public void ExecuteCommand(string sqlQuery, List<SqliteParameter>? sqlParameters = null)
    {
        using SqliteCommand command = CreateCommand(sqlQuery, sqlParameters);

        dbMutex.WaitOne();
        try
        {
            dbConnection.Open();
            command.ExecuteNonQuery();
        }
        finally
        {
            dbConnection.Close();
            dbMutex.ReleaseMutex();
        }
    }
}