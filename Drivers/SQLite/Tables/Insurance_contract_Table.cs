using System.Globalization;
using System.Text;
using Microsoft.Data.Sqlite;
using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;

namespace MyRestAPI.Drivers.SQLite.Tables;

public class Insurance_contract_Table : IInsurance_contract
{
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

    private const string DateTimeFormat = "yyyy-MM-dd HH:mm:ss";
    private const string SelectColumns = "Contract_id, Client_id, Type_id, Object_id, Manager_id, Date_of_conclusion, Start_contract_date, End_contract_date, Policy_cost, Coverage_amount, Status";

    private static DateTime ParseDateTime(string raw) =>
        DateTime.ParseExact(raw, DateTimeFormat, CultureInfo.InvariantCulture);

    private static string FormatDateTime(DateTime value) =>
        value.ToString(DateTimeFormat, CultureInfo.InvariantCulture);

    private static Insurance_contract MapRow(SqliteDataReader reader) => new()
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

    public List<Insurance_contract> Get() =>
        DAO.Instance.GetList($"SELECT {SelectColumns} FROM Insurance_contract ORDER BY Contract_id", MapRow);

    public Insurance_contract? Get(int id) =>
        DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Contract_id = @id",
            MapRow,
            [new SqliteParameter("@id", id)]);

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

    public void Delete(int id) =>
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Insurance_contract WHERE Contract_id = @id",
            [new SqliteParameter("@id", id)]);

    public List<Insurance_contract> GetByClientId(int clientId) =>
        DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Client_id = @clientId ORDER BY Contract_id",
            MapRow,
            [new SqliteParameter("@clientId", clientId)]);

    public List<Insurance_contract> GetByManagerId(int managerId) =>
        DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Manager_id = @managerId ORDER BY Contract_id",
            MapRow,
            [new SqliteParameter("@managerId", managerId)]);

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

    public void UpdateStatus(int id, string newStatus)
    {
        Insurance_contract.ValidateStatus(newStatus);

        DAO.Instance.ExecuteCommand(
            "UPDATE Insurance_contract SET Status = @status WHERE Contract_id = @id",
            [
                new SqliteParameter("@status", newStatus),
                new SqliteParameter("@id", id)
            ]);
    }

    public List<Insurance_contract> GetDealsReport(DateTime fromDate, DateTime toDate, int? managerId = null, string? status = null)
    {
        if (fromDate.Date > toDate.Date)
        {
            throw new ArgumentException("Дата начала периода не может быть позже даты окончания.", nameof(fromDate));
        }

        var sql = new StringBuilder(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Date_of_conclusion >= @fromDate AND Date_of_conclusion < @toDateExclusive");
        var parameters = new List<SqliteParameter>
        {
            new("@fromDate", FormatDateTime(fromDate.Date)),
            new("@toDateExclusive", FormatDateTime(toDate.Date.AddDays(1)))
        };

        if (managerId.HasValue)
        {
            sql.Append(" AND Manager_id = @managerId");
            parameters.Add(new SqliteParameter("@managerId", managerId.Value));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            Insurance_contract.ValidateStatus(status);
            sql.Append(" AND Status = @status");
            parameters.Add(new SqliteParameter("@status", status));
        }

        sql.Append(" ORDER BY Date_of_conclusion, Contract_id");
        return DAO.Instance.GetList(sql.ToString(), MapRow, parameters);
    }

    public List<Insurance_contract> GetExpiringContracts(int days)
    {
        if (days < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(days), "Количество дней не может быть отрицательным.");
        }

        DateTime todayStart = DateTime.Today;
        DateTime limitExclusive = todayStart.AddDays(days + 1);

        return DAO.Instance.GetList(
            $"""
            SELECT {SelectColumns}
            FROM Insurance_contract
            WHERE Status = @activeStatus
              AND End_contract_date >= @todayStart
              AND End_contract_date < @limitExclusive
            ORDER BY End_contract_date, Contract_id
            """,
            MapRow,
            [
                new SqliteParameter("@activeStatus", Insurance_contract.ActiveStatus),
                new SqliteParameter("@todayStart", FormatDateTime(todayStart)),
                new SqliteParameter("@limitExclusive", FormatDateTime(limitExclusive))
            ]);
    }
}
