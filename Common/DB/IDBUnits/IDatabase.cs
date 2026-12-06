namespace MyRestAPI.Common.DB.IDBUnits;

public interface IDatabase
{
    IClient Clients { get; }
    IManager Managers { get; }
    IInsurance_contract Contracts { get; }
    IObject Objects { get; }
    IType_of_insurance InsuranceTypes { get; }
    IType_of_object ObjectTypes { get; }
}
