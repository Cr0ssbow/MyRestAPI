using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;
using MySqlConnector;

namespace MyRestAPI.Drivers.MariaDB.Tables;

public class Type_of_object_Table : IType_of_object
{
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Type_of_object (
            Type_of_object_id INT AUTO_INCREMENT PRIMARY KEY,
            Type VARCHAR(50) NOT NULL
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    private const string SelectColumns = "Type_of_object_id, Type";

    private static Type_of_object MapRow(MySqlDataReader reader) => new()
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
            [new MySqlParameter("@id", id)]);

    public void Post(Type_of_object item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int? newId = DAO.Instance.GetValue<int>(
            "INSERT INTO Type_of_object (Type) VALUES (@type); SELECT LAST_INSERT_ID();",
            [new MySqlParameter("@type", item.Type)]);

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
                new MySqlParameter("@type", item.Type),
                new MySqlParameter("@id", id)
            ]);
    }

    public void Delete(int id) =>
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Type_of_object WHERE Type_of_object_id = @id",
            [new MySqlParameter("@id", id)]);
}
