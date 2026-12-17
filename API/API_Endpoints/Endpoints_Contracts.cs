using Microsoft.AspNetCore.Mvc;
using MyRestAPI.API.Singleton;
using MyRestAPI.Common.DB.Entity;

namespace MyRestAPI.API.API_Endpoints;

// Эндпоинты для работы со страховыми договорами и выборками по ним
[ApiController]
[Route("[controller]")]
public class Endpoints_Contracts : ControllerBase
{
    // Возвращает список всех страховых договоров
    [HttpGet]
    public ActionResult<List<Insurance_contract>> Get()
    {
        return Ok(DAO.Instance.Contracts.Get());
    }

    // Возвращает страховой договор по ID или 404, если запись не найдена
    [HttpGet("{id:int}")]
    public ActionResult<Insurance_contract> Get(int id)
    {
        var item = DAO.Instance.Contracts.Get(id);
        if (item == null) return NotFound(new { error = $"Договор с ID {id} не найден." });
        return Ok(item);
    }

    // Оформляет новый страховой договор и возвращает 201 с ссылкой на него
    [HttpPost]
    public IActionResult Post(Insurance_contract item)
    {
        DAO.Instance.Contracts.Post(item);
        return CreatedAtAction(nameof(Get), new { id = item.Contract_id }, item);
    }

    // Полностью обновляет данные страхового договора по ID
    [HttpPut("{id:int}")]
    public IActionResult Put(int id, Insurance_contract item)
    {
        var existing = DAO.Instance.Contracts.Get(id);
        if (existing == null) return NotFound(new { error = $"Договор с ID {id} не найден." });

        DAO.Instance.Contracts.Put(id, item);
        return NoContent();
    }

    // Удаляет страховой договор по ID
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var existing = DAO.Instance.Contracts.Get(id);
        if (existing == null) return NotFound(new { error = $"Договор с ID {id} не найден." });

        DAO.Instance.Contracts.Delete(id);
        return NoContent();
    }

    // Возвращает все договоры указанного клиента
    [HttpGet("by-client/{clientId:int}")]
    public ActionResult<List<Insurance_contract>> GetByClientId(int clientId)
    {
        return Ok(DAO.Instance.Contracts.GetByClientId(clientId));
    }

    // Возвращает все договоры, оформленные указанным менеджером
    [HttpGet("by-manager/{managerId:int}")]
    public ActionResult<List<Insurance_contract>> GetByManagerId(int managerId)
    {
        return Ok(DAO.Instance.Contracts.GetByManagerId(managerId));
    }

    // Возвращает договоры с указанным статусом (Активен, Завершён, Расторгнут)
    [HttpGet("by-status")]
    public ActionResult<List<Insurance_contract>> GetByStatus(string status)
    {
        return Ok(DAO.Instance.Contracts.GetByStatus(status));
    }

    // Точечно меняет статус договора после проверки допустимости значения
    [HttpPatch("{id:int}/status")]
    public IActionResult UpdateStatus(int id, string status)
    {
        try
        {
            Insurance_contract.ValidateStatus(status);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }

        var existing = DAO.Instance.Contracts.Get(id);
        if (existing == null) return NotFound(new { error = $"Договор с ID {id} не найден." });

        DAO.Instance.Contracts.UpdateStatus(id, status);
        return NoContent();
    }

    // Выбирает договоры по дате заключения [from; toExclusive) с опциональными фильтрами
    [HttpGet("by-conclusion-date")]
    public ActionResult<List<Insurance_contract>> GetByConclusionDateRange(
        DateTime from,
        DateTime toExclusive,
        int? managerId = null,
        string? status = null)
    {
        return Ok(DAO.Instance.Contracts.GetByConclusionDateRange(from, toExclusive, managerId, status));
    }

    // Выбирает договоры по дате окончания [from; toExclusive) для контроля истечения полисов
    [HttpGet("by-end-date")]
    public ActionResult<List<Insurance_contract>> GetByEndDateRange(
        DateTime from,
        DateTime toExclusive,
        string? status = null)
    {
        return Ok(DAO.Instance.Contracts.GetByEndDateRange(from, toExclusive, status));
    }
}
