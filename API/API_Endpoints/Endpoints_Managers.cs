using Microsoft.AspNetCore.Mvc;
using MyRestAPI.API.Singleton;
using MyRestAPI.Common.DB.Entity;

namespace MyRestAPI.API.API_Endpoints;

// Эндпоинты для работы с менеджерами (сотрудниками) страховой компании
[ApiController]
[Route("[controller]")]
public class Endpoints_Managers : ControllerBase
{
    // Возвращает список всех менеджеров
    [HttpGet]
    public ActionResult<List<Manager>> Get()
    {
        return Ok(DAO.Instance.Managers.Get());
    }

    // Возвращает менеджера по ID или 404, если запись не найдена
    [HttpGet("{id:int}")]
    public ActionResult<Manager> Get(int id)
    {
        var item = DAO.Instance.Managers.Get(id);
        if (item == null) return NotFound(new { error = $"Менеджер с ID {id} не найден." });
        return Ok(item);
    }

    // Добавляет нового менеджера и возвращает 201 с ссылкой на созданную запись
    [HttpPost]
    public IActionResult Post(Manager item)
    {
        DAO.Instance.Managers.Post(item);
        return CreatedAtAction(nameof(Get), new { id = item.Manager_id }, item);
    }

    // Полностью обновляет данные менеджера по ID
    [HttpPut("{id:int}")]
    public IActionResult Put(int id, Manager item)
    {
        var existing = DAO.Instance.Managers.Get(id);
        if (existing == null) return NotFound(new { error = $"Менеджер с ID {id} не найден." });

        DAO.Instance.Managers.Put(id, item);
        return NoContent();
    }

    // Удаляет менеджера по ID
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var existing = DAO.Instance.Managers.Get(id);
        if (existing == null) return NotFound(new { error = $"Менеджер с ID {id} не найден." });

        DAO.Instance.Managers.Delete(id);
        return NoContent();
    }

    // Ищет менеджера по адресу электронной почты
    [HttpGet("by-email")]
    public ActionResult<Manager> GetByEmail(string email)
    {
        var item = DAO.Instance.Managers.GetByEmail(email);
        if (item == null) return NotFound(new { error = $"Менеджер с email {email} не найден." });
        return Ok(item);
    }

    // Возвращает менеджеров с указанной должностью
    [HttpGet("by-post")]
    public ActionResult<List<Manager>> GetByPost(string post)
    {
        return Ok(DAO.Instance.Managers.GetByPost(post));
    }
}
