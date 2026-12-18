using Microsoft.Data.Sqlite;
using MyRestAPI.Common.DB.IDBUnits;
using Object = MyRestAPI.Common.DB.Entity.Object;

namespace MyRestAPI.Drivers.SQLite.Tables;

// Реализация таблицы Object (объекты страхования) для SQLite
public class Object_Table : IObject
{
    // SQL-скрипт создания таблицы с внешним ключом на Type_of_object (ON DELETE RESTRICT)
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Object (
            Object_id INTEGER PRIMARY KEY AUTOINCREMENT,
            Type_of_object_id INTEGER NOT NULL,
            Title TEXT NOT NULL,
            Identifier TEXT NOT NULL,
            Description TEXT NOT NULL,
            Estimated_value INTEGER NOT NULL,
            FOREIGN KEY (Type_of_object_id) REFERENCES Type_of_object(Type_of_object_id) ON DELETE RESTRICT
        );
        """;

    // Список выбираемых столбцов (порядок совпадает с индексами в MapRow)
    private const string SelectColumns =
        "Object_id, Type_of_object_id, Title, Identifier, Description, Estimated_value";

    // Преобразует текущую строку результата запроса в доменный объект Object
    private static Object MapRow(SqliteDataReader reader)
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
    private static List<SqliteParameter> BuildParameters(Object item, int? id = null)
    {
        var parameters = new List<SqliteParameter>
        {
            new("@typeOfObjectId", item.Type_of_object_id),
            new("@title", item.Title),
            new("@identifier", item.Identifier),
            new("@description", item.Description),
            new("@estimatedValue", item.Estimated_value)
        };

        if (id.HasValue)
        {
            parameters.Add(new SqliteParameter("@id", id.Value));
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
            [new SqliteParameter("@id", id)]);
    }

    // Добавляет новый объект страхования и записывает присвоенный БД ID обратно в item.Object_id
    public void Post(Object item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int? newId = DAO.Instance.GetValue<int>(
            """
            INSERT INTO Object (Type_of_object_id, Title, Identifier, Description, Estimated_value)
            VALUES (@typeOfObjectId, @title, @identifier, @description, @estimatedValue);
            SELECT last_insert_rowid();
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
            [new SqliteParameter("@id", id)]);
    }

    // Ищет объект по идентификатору (VIN, госномер, кадастровый номер); при пустой строке возвращает null
    public Object? GetByIdentifier(string identifier)
    {
        if (string.IsNullOrWhiteSpace(identifier))
        {
            return null;
        }

        // Сравнение в памяти через OrdinalIgnoreCase корректно работает с кириллицей (например, в госномерах)
        return Get()
            .FirstOrDefault(o => string.Equals(o.Identifier, identifier, StringComparison.OrdinalIgnoreCase));
    }

    // Выбирает все объекты страхования указанной категории, отсортированные по Object_id
    public List<Object> GetByTypeId(int typeOfObjectId)
    {
        return DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Object WHERE Type_of_object_id = @typeId ORDER BY Object_id",
            MapRow,
            [new SqliteParameter("@typeId", typeOfObjectId)]);
    }
}
