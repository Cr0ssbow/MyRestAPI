using MyRestAPI.Common.DB.Entity;

namespace MyRestAPI.Common.DB.IDBUnits;

public interface IInsurance_contract
{
    List<Insurance_contract> Get();
    Insurance_contract? Get(int id);
    void Post(Insurance_contract item);
    void Put(int id, Insurance_contract item);
    void Delete(int id);

    List<Insurance_contract> GetByClientId(int clientId); // Выборка всех договоров конкретного клиента

    List<Insurance_contract> GetByManagerId(int managerId); // Выборка всех договоров оформленных определенным менеджером

    List<Insurance_contract> GetByStatus(string status); // Фильтрация договоров по статусу Активен, Завершён, Расторгнут

    void UpdateStatus(int id, string newStatus); // Быстрое изменение статуса договора

    List<Insurance_contract> GetByConclusionDateRange(DateTime from, DateTime toExclusive, int? managerId = null, string? status = null); // Выборка договоров по дате заключения [from; toExclusive) с фильтрами

    List<Insurance_contract> GetByEndDateRange(DateTime from, DateTime toExclusive, string? status = null); // Выборка договоров по дате окончания [from; toExclusive) с фильтром по статусу
}