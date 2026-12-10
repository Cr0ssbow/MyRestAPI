using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;
using MySqlConnector;

namespace MyRestAPI.Drivers.MariaDB.Tables;

public class Type_of_insurance_Table : IType_of_insurance
{
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Type_of_insurance (
            Type_id INT AUTO_INCREMENT PRIMARY KEY,
            Name VARCHAR(50) NOT NULL,
            Description VARCHAR(500) NOT NULL,
            Price DECIMAL(10, 2) NOT NULL,
            Insurance_month INT NOT NULL
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    private const string SelectColumns = "Type_id, Name, Description, Price, Insurance_month";

    private static Type_of_insurance MapRow(MySqlDataReader reader) => new()
    {
        Type_id = reader.GetInt32(0),
        Name = reader.GetString(1),
        Description = reader.GetString(2),
        Price = reader.GetDecimal(3),
        Insurance_month = reader.GetInt32(4)
    };

    private static List<MySqlParameter> BuildParameters(Type_of_insurance item, int? id = null)
    {
        var parameters = new List<MySqlParameter>
        {
            new("@name", item.Name),
            new("@description", item.Description),
            new("@price", item.Price),
            new("@insuranceMonth", item.Insurance_month)
        };

        if (id.HasValue)
        {
            parameters.Add(new MySqlParameter("@id", id.Value));
        }

        return parameters;
    }

    public List<Type_of_insurance> Get() =>
        DAO.Instance.GetList($"SELECT {SelectColumns} FROM Type_of_insurance ORDER BY Type_id", MapRow);

    public Type_of_insurance? Get(int id) =>
        DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Type_of_insurance WHERE Type_id = @id",
            MapRow,
            [new MySqlParameter("@id", id)]);

    public void Post(Type_of_insurance item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int? newId = DAO.Instance.GetValue<int>(
            """
            INSERT INTO Type_of_insurance (Name, Description, Price, Insurance_month)
            VALUES (@name, @description, @price, @insuranceMonth);
            SELECT LAST_INSERT_ID();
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
            [new MySqlParameter("@id", id)]);
}
