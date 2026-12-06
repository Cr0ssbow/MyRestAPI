using MyRestAPI.Common;
using MyRestAPI.Common.DB.IDBUnits;
using MyRestAPI.Drivers.SQLite.Tables;

namespace MyRestAPI.Drivers.SQLite;

public class SqliteDatabase : IDatabase
{
    public IClient Clients => new Client_Table();
    public IManager Managers => new Manager_Table();
    public IInsurance_contract Contracts => new Insurance_contract_Table();
    public IObject Objects => new Object_Table();
    public IType_of_insurance InsuranceTypes => new Type_of_insurance_Table();
    public IType_of_object ObjectTypes => new Type_of_object_Table();

    public SqliteDatabase(DBConfig config)
    {
        DAO.Initialize(config);
        CreateTablesIfNotExists();
    }

    private void CreateTablesIfNotExists()
    {
        // Порядок создания учитывает зависимости внешних ключей
        string[] createScripts =
        [
            "PRAGMA foreign_keys = ON;",
            Type_of_object_Table.CreateSql,
            Type_of_insurance_Table.CreateSql,
            Manager_Table.CreateSql,
            Client_Table.CreateSql,
            Object_Table.CreateSql,
            Insurance_contract_Table.CreateSql
        ];

        foreach (var sql in createScripts)
        {
            DAO.Instance.ExecuteNonQuery(sql);
        }
    }
}
