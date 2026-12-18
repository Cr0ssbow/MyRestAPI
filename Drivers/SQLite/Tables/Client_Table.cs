using Microsoft.Data.Sqlite;
using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;

namespace MyRestAPI.Drivers.SQLite.Tables;

// Реализация таблицы Client (клиенты страховой компании) для SQLite
public class Client_Table : IClient
{
    // SQL-скрипт создания таблицы при первом запуске драйвера (BirthDate хранится как TEXT, Email допускает NULL)
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Client (
            ClientId INTEGER PRIMARY KEY AUTOINCREMENT,
            FullName TEXT NOT NULL,
            PassportSeries TEXT NOT NULL,
            PassportNumber TEXT NOT NULL,
            BirthDate TEXT NOT NULL,
            PhoneNumber TEXT NOT NULL,
            Address TEXT NOT NULL,
            Email TEXT
        );
        """;

    // Единый формат сериализации и разбора даты рождения в SQLite
    private const string DateFormat = "yyyy-MM-dd";
    // Список выбираемых столбцов (порядок совпадает с индексами в MapRow)
    private const string SelectColumns = "ClientId, FullName, PassportSeries, PassportNumber, BirthDate, PhoneNumber, Address, Email";

    // Преобразует текущую строку результата запроса в доменный объект Client
    private static Client MapRow(SqliteDataReader reader)
    {
        return new Client
        {
            ClientId = reader.GetInt32(0),
            FullName = reader.GetString(1),
            PassportSeries = reader.GetString(2),
            PassportNumber = reader.GetString(3),
            BirthDate = DateOnly.ParseExact(reader.GetString(4), DateFormat),
            PhoneNumber = reader.GetString(5),
            Address = reader.GetString(6),
            // Необязательное поле: NULL в БД преобразуем в null в модели
            Email = reader.IsDBNull(7) ? null : reader.GetString(7)
        };
    }

    // Собирает SQL-параметры из свойств клиента; для UPDATE дополнительно добавляется @id
    private static List<SqliteParameter> BuildParameters(Client item, int? id = null)
    {
        var parameters = new List<SqliteParameter>
        {
            new("@fullName", item.FullName),
            new("@passportSeries", item.PassportSeries),
            new("@passportNumber", item.PassportNumber),
            new("@birthDate", item.BirthDate.ToString(DateFormat)),
            new("@phoneNumber", item.PhoneNumber),
            new("@address", item.Address),
            // При отсутствии email передаём DBNull.Value вместо null
            new("@email", (object?)item.Email ?? DBNull.Value)
        };

        if (id.HasValue)
        {
            parameters.Add(new SqliteParameter("@id", id.Value));
        }

        return parameters;
    }

    // Возвращает всех клиентов, отсортированных по ID
    public List<Client> Get()
    {
        return DAO.Instance.GetList($"SELECT {SelectColumns} FROM Client ORDER BY ClientId", MapRow);
    }

    // Возвращает клиента по ID или null, если запись не найдена
    public Client? Get(int id)
    {
        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Client WHERE ClientId = @id",
            MapRow,
            [new SqliteParameter("@id", id)]);
    }

    // Добавляет нового клиента и записывает присвоенный БД ID обратно в item.ClientId
    public void Post(Client item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int? newId = DAO.Instance.GetValue<int>(
            """
            INSERT INTO Client (FullName, PassportSeries, PassportNumber, BirthDate, PhoneNumber, Address, Email)
            VALUES (@fullName, @passportSeries, @passportNumber, @birthDate, @phoneNumber, @address, @email);
            SELECT last_insert_rowid();
            """,
            BuildParameters(item));

        if (newId.HasValue)
        {
            item.ClientId = newId.Value;
        }
    }

    // Полностью обновляет данные клиента с указанным ID
    public void Put(int id, Client item)
    {
        ArgumentNullException.ThrowIfNull(item);

        DAO.Instance.ExecuteCommand(
            """
            UPDATE Client
            SET FullName = @fullName,
                PassportSeries = @passportSeries,
                PassportNumber = @passportNumber,
                BirthDate = @birthDate,
                PhoneNumber = @phoneNumber,
                Address = @address,
                Email = @email
            WHERE ClientId = @id
            """,
            BuildParameters(item, id));
    }

    // Удаляет клиента по ID (при наличии связанных договоров сработает ON DELETE RESTRICT)
    public void Delete(int id)
    {
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Client WHERE ClientId = @id",
            [new SqliteParameter("@id", id)]);
    }

    // Ищет клиента по серии и номеру паспорта; при пустых аргументах возвращает null без запроса к БД
    public Client? GetByPassport(string series, string number)
    {
        if (string.IsNullOrWhiteSpace(series) || string.IsNullOrWhiteSpace(number))
        {
            return null;
        }

        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Client WHERE PassportSeries = @series AND PassportNumber = @number",
            MapRow,
            [
                new SqliteParameter("@series", series),
                new SqliteParameter("@number", number)
            ]);
    }

    // Ищет клиента по номеру телефона; при пустой строке возвращает null без запроса к БД
    public Client? GetByPhone(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return null;
        }

        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Client WHERE PhoneNumber = @phoneNumber",
            MapRow,
            [new SqliteParameter("@phoneNumber", phoneNumber)]);
    }

    // Ищет клиентов по вхождению подстроки в ФИО без учёта регистра; при пустой строке возвращает пустой список
    public List<Client> SearchByName(string namePart)
    {
        if (string.IsNullOrWhiteSpace(namePart))
        {
            return [];
        }

        // Регистронезависимый поиск по кириллице без ограничений SQLite LIKE
        return Get()
            .Where(c => c.FullName.Contains(namePart, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
