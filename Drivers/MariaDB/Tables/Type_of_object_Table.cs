using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;
using MySqlConnector;

namespace MyRestAPI.Drivers.MariaDB.Tables;

// Реализация таблицы Type_of_object (категории объектов страхования) для MariaDB
public class Type_of_object_Table : IType_of_object
{
    // SQL-скрипт создания таблицы при первом запуске драйвера
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Type_of_object (
            Type_of_object_id INT AUTO_INCREMENT PRIMARY KEY,
            Type VARCHAR(50) NOT NULL
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    // Список выбираемых столбцов (порядок совпадает с индексами в MapRow)
    private const string SelectColumns = "Type_of_object_id, Type";

    // Преобразует текущую строку результата запроса в доменный объект Type_of_object
    private static Type_of_object MapRow(MySqlDataReader reader)
    {
        return new Type_of_object
        {
            Type_of_object_id = reader.GetInt32(0),
            Type = reader.GetString(1)
        };
    }

    // Возвращает все категории объектов страхования, отсортированные по ID
    public List<Type_of_object> Get()
    {
        return DAO.Instance.GetList($"SELECT {SelectColumns} FROM Type_of_object ORDER BY Type_of_object_id", MapRow);
    }

    // Возвращает категорию объекта по ID или null, если запись не найдена
    public Type_of_object? Get(int id)
    {
        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Type_of_object WHERE Type_of_object_id = @id",
            MapRow,
            [new MySqlParameter("@id", id)]);
    }

    // Добавляет новую категорию объекта и записывает присвоенный БД ID обратно в item.Type_of_object_id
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

    // Обновляет название категории объекта с указанным ID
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

    // Удаляет категорию объекта по ID (при наличии связанных объектов сработает ON DELETE RESTRICT)
    public void Delete(int id)
    {
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Type_of_object WHERE Type_of_object_id = @id",
            [new MySqlParameter("@id", id)]);
    }
}
