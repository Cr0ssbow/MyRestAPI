using System.Text;
using Microsoft.Data.Sqlite;
using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;

namespace MyRestAPI.Drivers.SQLite.Tables;

// Реализация таблицы Insurance_contract (страховые договоры) для SQLite
public class Insurance_contract_Table : IInsurance_contract
{
    // SQL-скрипт создания таблицы с внешними ключами на клиента, тариф, объект и менеджера (даты хранятся как TEXT)
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Insurance_contract (
            Contract_id INTEGER PRIMARY KEY AUTOINCREMENT,
            Client_id INTEGER NOT NULL,
            Type_id INTEGER NOT NULL,
            Object_id INTEGER NOT NULL,
            Manager_id INTEGER NOT NULL,
            Date_of_conclusion TEXT NOT NULL,
            Start_contract_date TEXT NOT NULL,
            End_contract_date TEXT NOT NULL,
            Policy_cost INTEGER NOT NULL,
            Coverage_amount INTEGER NOT NULL,
            Status TEXT NOT NULL,
            FOREIGN KEY (Client_id) REFERENCES Client(ClientId) ON DELETE RESTRICT,
            FOREIGN KEY (Type_id) REFERENCES Type_of_insurance(Type_id) ON DELETE RESTRICT,
            FOREIGN KEY (Object_id) REFERENCES Object(Object_id) ON DELETE RESTRICT,
            FOREIGN KEY (Manager_id) REFERENCES Manager(Manager_id) ON DELETE RESTRICT
        );
        """;

    // Лексикографически сортируемый формат даты и времени для строковых столбцов SQLite
    private const string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";
    // Список выбираемых столбцов (порядок совпадает с индексами в MapRow)
    private const string SelectColumns = "Contract_id, Client_id, Type_id, Object_id, Manager_id, Date_of_conclusion, Start_contract_date, End_contract_date, Policy_cost, Coverage_amount, Status";

    // Преобразует строку из столбца SQLite в DateTime по фиксированному формату
    private static DateTime ParseDateTime(string raw)
    {
        return DateTime.ParseExact(raw, DateTimeFormat, null);
    }

    // Форматирует DateTime в строку для сохранения и сравнения диапазонов в SQLite
    private static string FormatDateTime(DateTime value)
    {
        return value.ToString(DateTimeFormat);
    }

    // Преобразует текущую строку результата запроса в доменный объект Insurance_contract
    private static Insurance_contract MapRow(SqliteDataReader reader)
    {
        return new Insurance_contract
        {
            Contract_id = reader.GetInt32(0),
            Client_id = reader.GetInt32(1),
            Type_id = reader.GetInt32(2),
            Object_id = reader.GetInt32(3),
            Manager_id = reader.GetInt32(4),
            // Порядок присваивания важен для проверок в сеттерах дат
            Date_of_conclusion = ParseDateTime(reader.GetString(5)),
            Start_contract_date = ParseDateTime(reader.GetString(6)),
            End_contract_date = ParseDateTime(reader.GetString(7)),
            Policy_cost = reader.GetInt32(8),
            Coverage_amount = reader.GetInt32(9),
            Status = reader.GetString(10)
        };
    }

    // Собирает SQL-параметры из свойств договора; для UPDATE дополнительно добавляется @id
    private static List<SqliteParameter> BuildParameters(Insurance_contract item, int? id = null)
    {
        var parameters = new List<SqliteParameter>
        {
            new("@clientId", item.Client_id),
            new("@typeId", item.Type_id),
            new("@objectId", item.Object_id),
            new("@managerId", item.Manager_id),
            new("@dateOfConclusion", FormatDateTime(item.Date_of_conclusion)),
            new("@startContractDate", FormatDateTime(item.Start_contract_date)),
            new("@endContractDate", FormatDateTime(item.End_contract_date)),
            new("@policyCost", item.Policy_cost),
            new("@coverageAmount", item.Coverage_amount),
            new("@status", item.Status)
        };

        if (id.HasValue)
        {
            parameters.Add(new SqliteParameter("@id", id.Value));
        }

        return parameters;
    }

    // Возвращает все страховые договоры, отсортированные по ID
    public List<Insurance_contract> Get()
    {
        return DAO.Instance.GetList($"SELECT {SelectColumns} FROM Insurance_contract ORDER BY Contract_id", MapRow);
    }

    // Возвращает страховой договор по ID или null, если запись не найдена
    public Insurance_contract? Get(int id)
    {
        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Contract_id = @id",
            MapRow,
            [new SqliteParameter("@id", id)]);
    }

    // Добавляет новый страховой договор и записывает присвоенный БД ID обратно в item.Contract_id
    public void Post(Insurance_contract item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int? newId = DAO.Instance.GetValue<int>(
            """
            INSERT INTO Insurance_contract (
                Client_id, Type_id, Object_id, Manager_id,
                Date_of_conclusion, Start_contract_date, End_contract_date,
                Policy_cost, Coverage_amount, Status)
            VALUES (
                @clientId, @typeId, @objectId, @managerId,
                @dateOfConclusion, @startContractDate, @endContractDate,
                @policyCost, @coverageAmount, @status);
            SELECT last_insert_rowid();
            """,
            BuildParameters(item));

        if (newId.HasValue)
        {
            item.Contract_id = newId.Value;
        }
    }

    // Полностью обновляет данные страхового договора с указанным ID
    public void Put(int id, Insurance_contract item)
    {
        ArgumentNullException.ThrowIfNull(item);

        DAO.Instance.ExecuteCommand(
            """
            UPDATE Insurance_contract
            SET Client_id = @clientId,
                Type_id = @typeId,
                Object_id = @objectId,
                Manager_id = @managerId,
                Date_of_conclusion = @dateOfConclusion,
                Start_contract_date = @startContractDate,
                End_contract_date = @endContractDate,
                Policy_cost = @policyCost,
                Coverage_amount = @coverageAmount,
                Status = @status
            WHERE Contract_id = @id
            """,
            BuildParameters(item, id));
    }

    // Удаляет страховой договор по ID
    public void Delete(int id)
    {
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Insurance_contract WHERE Contract_id = @id",
            [new SqliteParameter("@id", id)]);
    }

    // Возвращает все договоры указанного клиента, отсортированные по Contract_id
    public List<Insurance_contract> GetByClientId(int clientId)
    {
        return DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Client_id = @clientId ORDER BY Contract_id",
            MapRow,
            [new SqliteParameter("@clientId", clientId)]);
    }

    // Возвращает все договоры, оформленные указанным менеджером, с сортировкой по Contract_id
    public List<Insurance_contract> GetByManagerId(int managerId)
    {
        return DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Manager_id = @managerId ORDER BY Contract_id",
            MapRow,
            [new SqliteParameter("@managerId", managerId)]);
    }

    // Фильтрует договоры по статусу; при пустой строке возвращает пустой список без запроса к БД
    public List<Insurance_contract> GetByStatus(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return [];
        }

        return DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Status = @status ORDER BY Contract_id",
            MapRow,
            [new SqliteParameter("@status", status)]);
    }

    // Точечно обновляет статус договора без перезаписи остальных полей (валидация статуса выполняется на уровне модели/API)
    public void UpdateStatus(int id, string newStatus)
    {
        DAO.Instance.ExecuteCommand(
            "UPDATE Insurance_contract SET Status = @status WHERE Contract_id = @id",
            [
                new SqliteParameter("@status", newStatus),
                new SqliteParameter("@id", id)
            ]);
    }

    // Выбирает договоры по дате заключения в интервале [from; toExclusive) с опциональными фильтрами по менеджеру и статусу
    public List<Insurance_contract> GetByConclusionDateRange(DateTime from, DateTime toExclusive, int? managerId = null, string? status = null)
    {
        return QueryByDateRange("Date_of_conclusion", from, toExclusive, managerId, status);
    }

    // Выбирает договоры по дате окончания в интервале [from; toExclusive) с опциональным фильтром по статусу
    public List<Insurance_contract> GetByEndDateRange(DateTime from, DateTime toExclusive, string? status = null)
    {
        return QueryByDateRange("End_contract_date", from, toExclusive, status: status);
    }

    // Общий запрос выборки по полуоткрытому диапазону дат [from; toExclusive) для указанного столбца
    // Параметр dateColumn передаётся только из внутренних методов класса
    private static List<Insurance_contract> QueryByDateRange(
        string dateColumn,
        DateTime from,
        DateTime toExclusive,
        int? managerId = null,
        string? status = null)
    {
        var sql = new StringBuilder(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE {dateColumn} >= @from AND {dateColumn} < @toExclusive");
        var parameters = new List<SqliteParameter>
        {
            new("@from", FormatDateTime(from)),
            new("@toExclusive", FormatDateTime(toExclusive))
        };

        if (managerId.HasValue)
        {
            sql.Append(" AND Manager_id = @managerId");
            parameters.Add(new SqliteParameter("@managerId", managerId.Value));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            sql.Append(" AND Status = @status");
            parameters.Add(new SqliteParameter("@status", status));
        }

        sql.Append($" ORDER BY {dateColumn}, Contract_id");
        return DAO.Instance.GetList(sql.ToString(), MapRow, parameters);
    }
}
