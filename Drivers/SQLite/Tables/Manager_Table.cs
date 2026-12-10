using Microsoft.Data.Sqlite;
using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;

namespace MyRestAPI.Drivers.SQLite.Tables;

public class Manager_Table : IManager
{
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Manager (
            Manager_id INTEGER PRIMARY KEY AUTOINCREMENT,
            Full_Manager_Name TEXT NOT NULL,
            Post TEXT NOT NULL,
            Phone_number TEXT NOT NULL,
            Email TEXT NOT NULL
        );
        """;

    private const string SelectColumns = "Manager_id, Full_Manager_Name, Post, Phone_number, Email";

    private static Manager MapRow(SqliteDataReader reader) => new()
    {
        Manager_id = reader.GetInt32(0),
        Full_Manager_Name = reader.GetString(1),
        Post = reader.GetString(2),
        Phone_number = reader.GetString(3),
        Email = reader.GetString(4)
    };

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

    public List<Manager> Get() =>
        DAO.Instance.GetList($"SELECT {SelectColumns} FROM Manager ORDER BY Manager_id", MapRow);

    public Manager? Get(int id) =>
        DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Manager WHERE Manager_id = @id",
            MapRow,
            [new SqliteParameter("@id", id)]);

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

    public void Delete(int id) =>
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Manager WHERE Manager_id = @id",
            [new SqliteParameter("@id", id)]);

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
