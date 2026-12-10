using Microsoft.Data.Sqlite;
using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;

namespace MyRestAPI.Drivers.SQLite.Tables;

public class Type_of_insurance_Table : IType_of_insurance
{
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Type_of_insurance (
            Type_id INTEGER PRIMARY KEY AUTOINCREMENT,
            Name TEXT NOT NULL,
            Description TEXT NOT NULL,
            Price NUMERIC NOT NULL,
            Insurance_month INTEGER NOT NULL
        );
        """;

    private const string SelectColumns = "Type_id, Name, Description, Price, Insurance_month";

    private static Type_of_insurance MapRow(SqliteDataReader reader) => new()
    {
        Type_id = reader.GetInt32(0),
        Name = reader.GetString(1),
        Description = reader.GetString(2),
        Price = reader.GetDecimal(3),
        Insurance_month = reader.GetInt32(4)
    };

    private static List<SqliteParameter> BuildParameters(Type_of_insurance item, int? id = null)
    {
        var parameters = new List<SqliteParameter>
        {
            new("@name", item.Name),
            new("@description", item.Description),
            new("@price", item.Price),
            new("@insuranceMonth", item.Insurance_month)
        };

        if (id.HasValue)
        {
            parameters.Add(new SqliteParameter("@id", id.Value));
        }

        return parameters;
    }

    public List<Type_of_insurance> Get() =>
        DAO.Instance.GetList($"SELECT {SelectColumns} FROM Type_of_insurance ORDER BY Type_id", MapRow);

    public Type_of_insurance? Get(int id) =>
        DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Type_of_insurance WHERE Type_id = @id",
            MapRow,
            [new SqliteParameter("@id", id)]);

    public void Post(Type_of_insurance item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int? newId = DAO.Instance.GetValue<int>(
            """
            INSERT INTO Type_of_insurance (Name, Description, Price, Insurance_month)
            VALUES (@name, @description, @price, @insuranceMonth);
            SELECT last_insert_rowid();
            """,
            BuildParameters(item));

        if (newId.HasValue)
        {
            item.Type_id = newId.Value;
        }
    }

    public void Put(int id, Type_of_insurance item)
    {
        ArgumentNullException.ThrowIfNull(item);

        DAO.Instance.ExecuteCommand(
            """
            UPDATE Type_of_insurance
            SET Name = @name,
                Description = @description,
                Price = @price,
                Insurance_month = @insuranceMonth
            WHERE Type_id = @id
            """,
            BuildParameters(item, id));
    }

    public void Delete(int id) =>
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Type_of_insurance WHERE Type_id = @id",
            [new SqliteParameter("@id", id)]);
}
