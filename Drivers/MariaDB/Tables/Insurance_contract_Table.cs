using System.Text;
using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;
using MySqlConnector;

namespace MyRestAPI.Drivers.MariaDB.Tables;

public class Insurance_contract_Table : IInsurance_contract
{
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Insurance_contract (
            Contract_id INT AUTO_INCREMENT PRIMARY KEY,
            Client_id INT NOT NULL,
            Type_id INT NOT NULL,
            Object_id INT NOT NULL,
            Manager_id INT NOT NULL,
            Date_of_conclusion DATETIME NOT NULL,
            Start_contract_date DATETIME NOT NULL,
            End_contract_date DATETIME NOT NULL,
            Policy_cost INT NOT NULL,
            Coverage_amount INT NOT NULL,
            Status VARCHAR(20) NOT NULL,
            CONSTRAINT FK_Contract_Client FOREIGN KEY (Client_id)
                REFERENCES Client(ClientId) ON DELETE RESTRICT,
            CONSTRAINT FK_Contract_Type FOREIGN KEY (Type_id)
                REFERENCES Type_of_insurance(Type_id) ON DELETE RESTRICT,
            CONSTRAINT FK_Contract_Object FOREIGN KEY (Object_id)
                REFERENCES Object(Object_id) ON DELETE RESTRICT,
            CONSTRAINT FK_Contract_Manager FOREIGN KEY (Manager_id)
                REFERENCES Manager(Manager_id) ON DELETE RESTRICT
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    private const string SelectColumns =
        "Contract_id, Client_id, Type_id, Object_id, Manager_id, Date_of_conclusion, Start_contract_date, End_contract_date, Policy_cost, Coverage_amount, Status";

    private static Insurance_contract MapRow(MySqlDataReader reader) => new()
    {
        Contract_id = reader.GetInt32(0),
        Client_id = reader.GetInt32(1),
        Type_id = reader.GetInt32(2),
        Object_id = reader.GetInt32(3),
        Manager_id = reader.GetInt32(4),
        // Порядок присваивания важен для проверок в сеттерах дат
        Date_of_conclusion = reader.GetDateTime(5),
        Start_contract_date = reader.GetDateTime(6),
        End_contract_date = reader.GetDateTime(7),
        Policy_cost = reader.GetInt32(8),
        Coverage_amount = reader.GetInt32(9),
        Status = reader.GetString(10)
    };

    private static List<MySqlParameter> BuildParameters(Insurance_contract item, int? id = null)
    {
        var parameters = new List<MySqlParameter>
        {
            new("@clientId", item.Client_id),
            new("@typeId", item.Type_id),
            new("@objectId", item.Object_id),
            new("@managerId", item.Manager_id),
            new("@dateOfConclusion", item.Date_of_conclusion),
            new("@startContractDate", item.Start_contract_date),
            new("@endContractDate", item.End_contract_date),
            new("@policyCost", item.Policy_cost),
            new("@coverageAmount", item.Coverage_amount),
            new("@status", item.Status)
        };

        if (id.HasValue)
        {
            parameters.Add(new MySqlParameter("@id", id.Value));
        }

        return parameters;
    }

    public List<Insurance_contract> Get() =>
        DAO.Instance.GetList($"SELECT {SelectColumns} FROM Insurance_contract ORDER BY Contract_id", MapRow);

    public Insurance_contract? Get(int id) =>
        DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Contract_id = @id",
            MapRow,
            [new MySqlParameter("@id", id)]);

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
            SELECT LAST_INSERT_ID();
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
            [new MySqlParameter("@id", id)]);

    public List<Insurance_contract> GetByClientId(int clientId) =>
        DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Client_id = @clientId ORDER BY Contract_id",
            MapRow,
            [new MySqlParameter("@clientId", clientId)]);

    public List<Insurance_contract> GetByManagerId(int managerId) =>
        DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Manager_id = @managerId ORDER BY Contract_id",
            MapRow,
            [new MySqlParameter("@managerId", managerId)]);

    public List<Insurance_contract> GetByStatus(string status)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            return [];
        }

        return DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Insurance_contract WHERE Status = @status ORDER BY Contract_id",
            MapRow,
            [new MySqlParameter("@status", status)]);
    }

    public void UpdateStatus(int id, string newStatus)
    {
        Insurance_contract.ValidateStatus(newStatus);

        DAO.Instance.ExecuteCommand(
            "UPDATE Insurance_contract SET Status = @status WHERE Contract_id = @id",
            [
                new MySqlParameter("@status", newStatus),
                new MySqlParameter("@id", id)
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
        var parameters = new List<MySqlParameter>
        {
            new("@fromDate", fromDate.Date),
            new("@toDateExclusive", toDate.Date.AddDays(1))
        };

        if (managerId.HasValue)
        {
            sql.Append(" AND Manager_id = @managerId");
            parameters.Add(new MySqlParameter("@managerId", managerId.Value));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            Insurance_contract.ValidateStatus(status);
            sql.Append(" AND Status = @status");
            parameters.Add(new MySqlParameter("@status", status));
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
                new MySqlParameter("@activeStatus", Insurance_contract.ActiveStatus),
                new MySqlParameter("@todayStart", todayStart),
                new MySqlParameter("@limitExclusive", limitExclusive)
            ]);
    }
}
