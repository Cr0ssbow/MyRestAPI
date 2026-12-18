using MyRestAPI.Common.DB.IDBUnits;
using MySqlConnector;
using Object = MyRestAPI.Common.DB.Entity.Object;

namespace MyRestAPI.Drivers.MariaDB.Tables;

// Реализация таблицы Object (объекты страхования) для MariaDB
public class Object_Table : IObject
{
    // SQL-скрипт создания таблицы с внешним ключом на Type_of_object (ON DELETE RESTRICT)
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Object (
            Object_id INT AUTO_INCREMENT PRIMARY KEY,
            Type_of_object_id INT NOT NULL,
            Title VARCHAR(100) NOT NULL,
            Identifier VARCHAR(50) NOT NULL,
            Description VARCHAR(500) NOT NULL,
            Estimated_value INT NOT NULL,
            CONSTRAINT FK_Object_Type_of_object FOREIGN KEY (Type_of_object_id)
                REFERENCES Type_of_object(Type_of_object_id) ON DELETE RESTRICT
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    // Список выбираемых столбцов (порядок совпадает с индексами в MapRow)
    private const string SelectColumns =
        "Object_id, Type_of_object_id, Title, Identifier, Description, Estimated_value";

    // Преобразует текущую строку результата запроса в доменный объект Object
    private static Object MapRow(MySqlDataReader reader)
    {
        return new Object
        {
            Object_id = reader.GetInt32(0),
            Type_of_object_id = reader.GetInt32(1),
            Title = reader.GetString(2),
            Identifier = reader.GetString(3),
            Description = reader.GetString(4),
            Estimated_value = reader.GetInt32(5)
        };
    }

    // Собирает SQL-параметры из свойств объекта страхования; для UPDATE дополнительно добавляется @id
    private static List<MySqlParameter> BuildParameters(Object item, int? id = null)
    {
        var parameters = new List<MySqlParameter>
        {
            new("@typeOfObjectId", item.Type_of_object_id),
            new("@title", item.Title),
            new("@identifier", item.Identifier),
            new("@description", item.Description),
            new("@estimatedValue", item.Estimated_value)
        };

        if (id.HasValue)
        {
            parameters.Add(new MySqlParameter("@id", id.Value));
        }

        return parameters;
    }

    // Возвращает все объекты страхования, отсортированные по ID
    public List<Object> Get()
    {
        return DAO.Instance.GetList($"SELECT {SelectColumns} FROM Object ORDER BY Object_id", MapRow);
    }

    // Возвращает объект страхования по ID или null, если запись не найдена
    public Object? Get(int id)
    {
        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Object WHERE Object_id = @id",
            MapRow,
            [new MySqlParameter("@id", id)]);
    }

    // Добавляет новый объект страхования и записывает присвоенный БД ID обратно в item.Object_id
    public void Post(Object item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int? newId = DAO.Instance.GetValue<int>(
            """
            INSERT INTO Object (Type_of_object_id, Title, Identifier, Description, Estimated_value)
            VALUES (@typeOfObjectId, @title, @identifier, @description, @estimatedValue);
            SELECT LAST_INSERT_ID();
            """,
            BuildParameters(item));

        if (newId.HasValue)
        {
            item.Object_id = newId.Value;
        }
    }

    // Полностью обновляет данные объекта страхования с указанным ID
    public void Put(int id, Object item)
    {
        ArgumentNullException.ThrowIfNull(item);

        DAO.Instance.ExecuteCommand(
            """
            UPDATE Object
            SET Type_of_object_id = @typeOfObjectId,
                Title = @title,
                Identifier = @identifier,
                Description = @description,
                Estimated_value = @estimatedValue
            WHERE Object_id = @id
            """,
            BuildParameters(item, id));
    }

    // Удаляет объект страхования по ID (при наличии договоров сработает ON DELETE RESTRICT)
    public void Delete(int id)
    {
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Object WHERE Object_id = @id",
            [new MySqlParameter("@id", id)]);
    }

    // Ищет объект по идентификатору (VIN, госномер, кадастровый номер); при пустой строке возвращает null
    public Object? GetByIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return null;
        }

        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Object WHERE Identifier = @identifier",
            MapRow,
            [new MySqlParameter("@identifier", identifier)]);
    }

    // Выбирает все объекты страхования указанной категории, отсортированные по Object_id
    public List<Object> GetByTypeId(int typeOfObjectId)
    {
        return DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Object WHERE Type_of_object_id = @typeId ORDER BY Object_id",
            MapRow,
            [new MySqlParameter("@typeId", typeOfObjectId)]);
    }
}
