using System.Globalization;
using Microsoft.Data.Sqlite;
using MyRestAPI.Common.DB.Entity;
using MyRestAPI.Common.DB.IDBUnits;

namespace MyRestAPI.Drivers.SQLite.Tables;

public class Client_Table : IClient
{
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

    private const string DateFormat = "yyyy-MM-dd";
    private const string SelectColumns =
        "ClientId, FullName, PassportSeries, PassportNumber, BirthDate, PhoneNumber, Address, Email";

    private static Client MapRow(SqliteDataReader reader) => new()
    {
        ClientId = reader.GetInt32(0),
        FullName = reader.GetString(1),
        PassportSeries = reader.GetString(2),
        PassportNumber = reader.GetString(3),
        BirthDate = DateOnly.ParseExact(reader.GetString(4), DateFormat, CultureInfo.InvariantCulture),
        PhoneNumber = reader.GetString(5),
        Address = reader.GetString(6),
        Email = reader.IsDBNull(7) ? null : reader.GetString(7)
    };

    private static List<SqliteParameter> BuildParameters(Client item, int? id = null)
    {
        var parameters = new List<SqliteParameter>
        {
            new("@fullName", item.FullName),
            new("@passportSeries", item.PassportSeries),
            new("@passportNumber", item.PassportNumber),
            new("@birthDate", item.BirthDate.ToString(DateFormat, CultureInfo.InvariantCulture)),
            new("@phoneNumber", item.PhoneNumber),
            new("@address", item.Address),
            new("@email", (object?)item.Email ?? DBNull.Value)
        };

        if (id.HasValue)
        {
            parameters.Add(new SqliteParameter("@id", id.Value));
        }

        return parameters;
    }

    public List<Client> Get() =>
        DAO.Instance.GetList($"SELECT {SelectColumns} FROM Client ORDER BY ClientId", MapRow);

    public Client? Get(int id) =>
        DAO.Instance.GetObject(
            $"SELECT {SelectColumns} FROM Client WHERE ClientId = @id",
            MapRow,
            [new SqliteParameter("@id", id)]);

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
            [new SqliteParameter("@id", id)]);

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
