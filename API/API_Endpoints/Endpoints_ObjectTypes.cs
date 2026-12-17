using Microsoft.AspNetCore.Mvc;
using MyRestAPI.API.Singleton;
using MyRestAPI.Common.DB.Entity;

namespace MyRestAPI.API.API_Endpoints;

// Эндпоинты для работы с категориями (типами) объектов страхования
[ApiController]
[Route("[controller]")]
public class Endpoints_ObjectTypes : ControllerBase
{
    // Возвращает список всех категорий объектов
    [HttpGet]
    public ActionResult<List<Type_of_object>> Get()
    {
        return Ok(DAO.Instance.ObjectTypes.Get());
    }

    // Возвращает категорию объекта по ID или 404, если запись не найдена
    [HttpGet("{id:int}")]
    public ActionResult<Type_of_object> Get(int id)
    {
        var item = DAO.Instance.ObjectTypes.Get(id);
        if (item == null) return NotFound(new { error = $"Тип объекта с ID {id} не найден." });
        return Ok(item);
    }

    // Добавляет новую категорию объекта и возвращает 201 с ссылкой на созданную запись
    [HttpPost]
    public IActionResult Post(Type_of_object item)
    {
        DAO.Instance.ObjectTypes.Post(item);
        return CreatedAtAction(nameof(Get), new { id = item.Type_of_object_id }, item);
    }

    // Обновляет категорию объекта по ID
    [HttpPut("{id:int}")]
    public IActionResult Put(int id, Type_of_object item)
    {
        var existing = DAO.Instance.ObjectTypes.Get(id);
        if (existing == null) return NotFound(new { error = $"Тип объекта с ID {id} не найден." });

        DAO.Instance.ObjectTypes.Put(id, item);
        return NoContent();
    }

    // Удаляет категорию объекта по ID
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var existing = DAO.Instance.ObjectTypes.Get(id);
        if (existing == null) return NotFound(new { error = $"Тип объекта с ID {id} не найден." });

        DAO.Instance.ObjectTypes.Delete(id);
        return NoContent();
    }
}
