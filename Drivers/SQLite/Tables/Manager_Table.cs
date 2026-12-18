using Microsoft.Data.Sqlite;
using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;

namespace MyRestAPI.Drivers.SQLite.Tables;

// Реализация таблицы Manager (менеджеры/сотрудники) для SQLite
public class Manager_Table : IManager
{
    // SQL-скрипт создания таблицы при первом запуске драйвера
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Manager (
            Manager_id INTEGER PRIMARY KEY AUTOINCREMENT,
            Full_Manager_Name TEXT NOT NULL,
            Post TEXT NOT NULL,
            Phone_number TEXT NOT NULL,
            Email TEXT NOT NULL
        );
        """;

    // Список выбираемых столбцов (порядок совпадает с индексами в MapRow)
    private const string SelectColumns = "Manager_id, Full_Manager_Name, Post, Phone_number, Email";

    // Преобразует текущую строку результата запроса в доменный объект Manager
    private static Manager MapRow(SqliteDataReader reader)
    {
        return new Manager
        {
            Manager_id = reader.GetInt32(0),
            Full_Manager_Name = reader.GetString(1),
            Post = reader.GetString(2),
            Phone_number = reader.GetString(3),
            Email = reader.GetString(4)
        };
    }

    // Собирает SQL-параметры из свойств менеджера; для UPDATE дополнительно добавляется @id
    private static List<SqliteParameter> BuildParameters(Manager item, int? id = null)
    {
        var parameters = new List<SqliteParameter>
        {
            new("@fullName", item.Full_Manager_Name),
            new("@post", item.Post),
            new("@phone", item.Phone_number),
            new("@email", item.Email)
        };

        if (id.HasValue)
        {
            parameters.Add(new SqliteParameter("@id", id.Value));
        }

        return parameters;
    }

    // Возвращает всех менеджеров, отсортированных по ID
    public List<Manager> Get()
    {
        return DAO.Instance.GetList($"SELECT {SelectColumns} FROM Manager ORDER BY Manager_id", MapRow);
    }

    // Возвращает менеджера по ID или null, если запись не найдена
    public Manager? Get(int id)
    {
        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Manager WHERE Manager_id = @id",
            MapRow,
            [new SqliteParameter("@id", id)]);
    }

    // Добавляет нового менеджера и записывает присвоенный БД ID обратно в item.Manager_id
    public void Post(Manager item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int? newId = DAO.Instance.GetValue<int>(
            """
            INSERT INTO Manager (Full_Manager_Name, Post, Phone_number, Email)
            VALUES (@fullName, @post, @phone, @email);
            SELECT last_insert_rowid();
            """,
            BuildParameters(item));

        if (newId.HasValue)
        {
            item.Manager_id = newId.Value;
        }
    }

    // Полностью обновляет данные менеджера с указанным ID
    public void Put(int id, Manager item)
    {
        ArgumentNullException.ThrowIfNull(item);

        DAO.Instance.ExecuteCommand(
            """
            UPDATE Manager
            SET Full_Manager_Name = @fullName,
                Post = @post,
                Phone_number = @phone,
                Email = @email
            WHERE Manager_id = @id
            """,
            BuildParameters(item, id));
    }

    // Удаляет менеджера по ID (при наличии связанных договоров сработает ON DELETE RESTRICT)
    public void Delete(int id)
    {
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Manager WHERE Manager_id = @id",
            [new SqliteParameter("@id", id)]);
    }

    // Ищет менеджера по email (без учёта регистра для ASCII через COLLATE NOCASE); при пустой строке возвращает null
    public Manager? GetByEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Manager WHERE Email = @email COLLATE NOCASE",
            MapRow,
            [new SqliteParameter("@email", email)]);
    }

    // Выбирает менеджеров с указанной должностью (без учёта регистра); при пустой строке возвращает пустой список
    public List<Manager> GetByPost(string post)
    {
        if (string.IsNullOrWhiteSpace(post))
        {
            return [];
        }

        // Встроенный NOCASE/LOWER в SQLite не учитывает регистр кириллицы, поэтому сравниваем через OrdinalIgnoreCase
        return Get()
            .Where(m => string.Equals(m.Post, post, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
