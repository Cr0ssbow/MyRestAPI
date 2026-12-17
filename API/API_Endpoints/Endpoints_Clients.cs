using Microsoft.AspNetCore.Mvc;
using MyRestAPI.API.Singleton;
using MyRestAPI.Common.DB.Entity;

namespace MyRestAPI.API.API_Endpoints;

// Эндпоинты для работы с клиентами страховой компании
[ApiController]
[Route("[controller]")]
public class Endpoints_Clients : ControllerBase
{
    // Возвращает список всех клиентов
    [HttpGet]
    public ActionResult<List<Client>> Get()
    {
        return Ok(DAO.Instance.Clients.Get());
    }

    // Возвращает клиента по его ID или 404, если запись не найдена
    [HttpGet("{id:int}")]
    public ActionResult<Client> Get(int id)
    {
        var item = DAO.Instance.Clients.Get(id);
        if (item == null) return NotFound(new { error = $"Клиент с ID {id} не найден." });
        return Ok(item);
    }

    // Создаёт нового клиента и возвращает 201 с ссылкой на созданную запись
    [HttpPost]
    public IActionResult Post(Client item)
    {
        DAO.Instance.Clients.Post(item);
        return CreatedAtAction(nameof(Get), new { id = item.ClientId }, item);
    }

    // Полностью обновляет данные клиента по ID
    [HttpPut("{id:int}")]
    public IActionResult Put(int id, Client item)
    {
        var existing = DAO.Instance.Clients.Get(id);
        if (existing == null) return NotFound(new { error = $"Клиент с ID {id} не найден." });

        DAO.Instance.Clients.Put(id, item);
        return NoContent();
    }

    // Удаляет клиента по ID (если есть связанные договоры, БД вернёт ошибку ограничения)
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var existing = DAO.Instance.Clients.Get(id);
        if (existing == null) return NotFound(new { error = $"Клиент с ID {id} не найден." });

        DAO.Instance.Clients.Delete(id);
        return NoContent();
    }

    // Ищет клиента по серии и номеру паспорта
    [HttpGet("by-passport")]
    public ActionResult<Client> GetByPassport(string series, string number)
    {
        var item = DAO.Instance.Clients.GetByPassport(series, number);
        if (item == null) return NotFound(new { error = $"Клиент с паспортом {series} {number} не найден." });
        return Ok(item);
    }

    // Ищет клиента по номеру телефона
    [HttpGet("by-phone")]
    public ActionResult<Client> GetByPhone(string phoneNumber)
    {
        var item = DAO.Instance.Clients.GetByPhone(phoneNumber);
        if (item == null) return NotFound(new { error = $"Клиент с телефоном {phoneNumber} не найден." });
        return Ok(item);
    }

    // Ищет клиентов по совпадению части ФИО
    [HttpGet("search")]
    public ActionResult<List<Client>> SearchByName(string namePart)
    {
        return Ok(DAO.Instance.Clients.SearchByName(namePart));
    }
}
