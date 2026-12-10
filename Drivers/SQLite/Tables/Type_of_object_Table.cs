using Microsoft.Data.Sqlite;
using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;

namespace MyRestAPI.Drivers.SQLite.Tables;

public class Type_of_object_Table : IType_of_object
{
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Type_of_object (
            Type_of_object_id INTEGER PRIMARY KEY AUTOINCREMENT,
            Type TEXT NOT NULL
        );
        """;

    private const string SelectColumns = "Type_of_object_id, Type";

    private static Type_of_object MapRow(SqliteDataReader reader) => new()
    {
        Type_of_object_id = reader.GetInt32(0),
        Type = reader.GetString(1)
    };

    public List<Type_of_object> Get() =>
        DAO.Instance.GetList($"SELECT {SelectColumns} FROM Type_of_object ORDER BY Type_of_object_id", MapRow);

    public Type_of_object? Get(int id) =>
        DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Type_of_object WHERE Type_of_object_id = @id",
            MapRow,
            [new SqliteParameter("@id", id)]);

    public void Post(Type_of_object item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int? newId = DAO.Instance.GetValue<int>(
            "INSERT INTO Type_of_object (Type) VALUES (@type); SELECT last_insert_rowid();",
            [new SqliteParameter("@type", item.Type)]);

        if (newId.HasValue)
        {
            item.Type_of_object_id = newId.Value;
        }
    }

    public void Put(int id, Type_of_object item)
    {
        ArgumentNullException.ThrowIfNull(item);

        DAO.Instance.ExecuteCommand(
            "UPDATE Type_of_object SET Type = @type WHERE Type_of_object_id = @id",
            [
                new SqliteParameter("@type", item.Type),
                new SqliteParameter("@id", id)
            ]);
    }

    public void Delete(int id) =>
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Type_of_object WHERE Type_of_object_id = @id",
            [new SqliteParameter("@id", id)]);
}
