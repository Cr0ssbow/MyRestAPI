using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;
using MySqlConnector;

namespace MyRestAPI.Drivers.MariaDB.Tables;

// Реализация таблицы Type_of_insurance (виды и тарифы страхования) для MariaDB
public class Type_of_insurance_Table : IType_of_insurance
{
    // SQL-скрипт создания таблицы при первом запуске драйвера
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Type_of_insurance (
            Type_id INT AUTO_INCREMENT PRIMARY KEY,
            Name VARCHAR(50) NOT NULL,
            Description VARCHAR(500) NOT NULL,
            Price DECIMAL(10, 2) NOT NULL,
            Insurance_month INT NOT NULL
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    // Список выбираемых столбцов (порядок совпадает с индексами в MapRow)
    private const string SelectColumns = "Type_id, Name, Description, Price, Insurance_month";

    // Преобразует текущую строку результата запроса в доменный объект Type_of_insurance
    private static Type_of_insurance MapRow(MySqlDataReader reader)
    {
        return new Type_of_insurance
        {
            Type_id = reader.GetInt32(0),
            Name = reader.GetString(1),
            Description = reader.GetString(2),
            Price = reader.GetDecimal(3),
            Insurance_month = reader.GetInt32(4)
        };
    }

    // Собирает SQL-параметры из свойств тарифа; для UPDATE дополнительно добавляется @id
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

    // Возвращает все виды страхования, отсортированные по ID
    public List<Type_of_insurance> Get()
    {
        return DAO.Instance.GetList($"SELECT {SelectColumns} FROM Type_of_insurance ORDER BY Type_id", MapRow);
    }

    // Возвращает вид страхования по ID или null, если запись не найдена
    public Type_of_insurance? Get(int id)
    {
        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Type_of_insurance WHERE Type_id = @id",
            MapRow,
            [new MySqlParameter("@id", id)]);
    }

    // Добавляет новый вид страхования и записывает присвоенный БД ID обратно в item.Type_id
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

    // Полностью обновляет поля вида страхования с указанным ID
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

    // Удаляет вид страхования по ID (при наличии договоров сработает ON DELETE RESTRICT)
    public void Delete(int id)
    {
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Type_of_insurance WHERE Type_id = @id",
            [new MySqlParameter("@id", id)]);
    }
}
