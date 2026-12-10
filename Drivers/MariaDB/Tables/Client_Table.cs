using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;
using MySqlConnector;

namespace MyRestAPI.Drivers.MariaDB.Tables;

public class Client_Table : IClient
{
    internal const string CreateSql = """
        CREATE TABLE IF NOT EXISTS Client (
            ClientId INT AUTO_INCREMENT PRIMARY KEY,
            FullName VARCHAR(150) NOT NULL,
            PassportSeries VARCHAR(4) NOT NULL,
            PassportNumber VARCHAR(6) NOT NULL,
            BirthDate DATE NOT NULL,
            PhoneNumber VARCHAR(15) NOT NULL,
            Address VARCHAR(200) NOT NULL,
            Email VARCHAR(100) NULL
        ) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4;
        """;

    private const string SelectColumns =
        "ClientId, FullName, PassportSeries, PassportNumber, BirthDate, PhoneNumber, Address, Email";

    private static Client MapRow(MySqlDataReader reader) => new()
    {
        ClientId = reader.GetInt32(0),
        FullName = reader.GetString(1),
        PassportSeries = reader.GetString(2),
        PassportNumber = reader.GetString(3),
        BirthDate = reader.GetDateOnly(4),
        PhoneNumber = reader.GetString(5),
        Address = reader.GetString(6),
        Email = reader.IsDBNull(7) ? null : reader.GetString(7)
    };

    private static List<MySqlParameter> BuildParameters(Client item, int? id = null)
    {
        var parameters = new List<MySqlParameter>
        {
            new("@fullName", item.FullName),
            new("@passportSeries", item.PassportSeries),
            new("@passportNumber", item.PassportNumber),
            new("@birthDate", item.BirthDate),
            new("@phoneNumber", item.PhoneNumber),
            new("@address", item.Address),
            new("@email", (object?)item.Email ?? DBNull.Value)
        };

        if (id.HasValue)
        {
            parameters.Add(new MySqlParameter("@id", id.Value));
        }

        return parameters;
    }

    public List<Client> Get() =>
        DAO.Instance.GetList($"SELECT {SelectColumns} FROM Client ORDER BY ClientId", MapRow);

    public Client? Get(int id) =>
        DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Client WHERE ClientId = @id",
            MapRow,
            [new MySqlParameter("@id", id)]);

    public void Post(Client item)
    {
        ArgumentNullException.ThrowIfNull(item);

        int? newId = DAO.Instance.GetValue<int>(
            """
            INSERT INTO Client (FullName, PassportSeries, PassportNumber, BirthDate, PhoneNumber, Address, Email)
            VALUES (@fullName, @passportSeries, @passportNumber, @birthDate, @phoneNumber, @address, @email);
            SELECT LAST_INSERT_ID();
            """,
            BuildParameters(item));

        if (newId.HasValue)
        {
            item.ClientId = newId.Value;
        }
    }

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

    public void Delete(int id) =>
        DAO.Instance.ExecuteCommand(
            "DELETE FROM Client WHERE ClientId = @id",
            [new MySqlParameter("@id", id)]);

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
                new MySqlParameter("@series", series),
                new MySqlParameter("@number", number)
            ]);
    }

    public Client? GetByPhone(string phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            return null;
        }

        return DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Client WHERE PhoneNumber = @phoneNumber",
            MapRow,
            [new MySqlParameter("@phoneNumber", phoneNumber)]);
    }

    public List<Client> SearchByName(string namePart)
    {
        if (string.IsNullOrWhiteSpace(namePart))
        {
            return [];
        }

        string escaped = namePart
            .Replace("\\", "\\\\")
            .Replace("%", "\\%")
            .Replace("_", "\\_");

        return DAO.Instance.GetList(
            $"SELECT {SelectColumns} FROM Client WHERE FullName LIKE @pattern ORDER BY ClientId",
            MapRow,
            [new MySqlParameter("@pattern", $"%{escaped}%")]);
    }
}
