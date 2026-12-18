using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;
using MySqlConnector;

namespace MyRestAPI.Drivers.MariaDB.Tables;

// Реализация таблицы Manager (менеджеры/сотрудники) для MariaDB
public class Manager_Table : IManager
{
    // SQL-скрипт создания таблицы при первом запуске драйвера
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Manager (
            Manager_id INT AUTO_INCREMENT PRIMARY KEY,
            Full_Manager_Name VARCHAR(150) NOT NULL,
            Post VARCHAR(50) NOT NULL,
            Phone_number VARCHAR(15) NOT NULL,
            Email VARCHAR(100) NOT NULL
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    // Список выбираемых столбцов (порядок совпадает с индексами в MapRow)
    private const string SelectColumns = "Manager_id, Full_Manager_Name, Post, Phone_number, Email";

    // Преобразует текущую строку результата запроса в доменный объект Manager
    private static Manager MapRow(MySqlDataReader reader)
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
    private static List<MySqlParameter> BuildParameters(Manager item, int? id = null)
    {
        var parameters = new List<MySqlParameter>
        {
            new("@fullName", item.Full_Manager_Name),
            new("@post", item.Post),
            new("@phone", item.Phone_number),
            new("@email", item.Email)
        };

        if (id.HasValue)
        {
            parameters.Add(new MySqlParameter("@id", id.Value));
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
            [new MySqlParameter("@id", id)]);
    }

    // Добавляет нового менеджера и записывает присвоенный БД ID обратно в item.Manager_id
    public void Post(Manager item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int? newId = DAO.Instance.GetValue<int>(
            """
            INSERT INTO Manager (Full_Manager_Name, Post, Phone_number, Email)
            VALUES (@fullName, @post, @phone, @email);
            SELECT LAST_INSERT_ID();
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
            [new MySqlParameter("@id", id)]);
    }

    // Ищет менеджера по email; при пустой строке возвращает null без запроса к БД
    public Manager? GetByEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Manager WHERE Email = @email",
            MapRow,
            [new MySqlParameter("@email", email)]);
    }

    // Выбирает менеджеров с указанной должностью; при пустой строке возвращает пустой список
    public List<Manager> GetByPost(string post)
    {
        if (string.IsNullOrWhiteSpace(post))
        {
            return [];
        }

        return DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Manager WHERE Post = @post ORDER BY Manager_id",
            MapRow,
            [new MySqlParameter("@post", post)]);
    }
}
