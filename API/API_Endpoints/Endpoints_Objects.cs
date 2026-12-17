using Microsoft.AspNetCore.Mvc;
using MyRestAPI.API.Singleton;
using Object = MyRestAPI.Common.DB.Entity.Object;

namespace MyRestAPI.API.API_Endpoints;

// Эндпоинты для работы с объектами страхования
[ApiController]
[Route("[controller]")]
public class Endpoints_Objects : ControllerBase
{
    // Возвращает список всех объектов страхования
    [HttpGet]
    public ActionResult<List<Object>> Get()
    {
        return Ok(DAO.Instance.Objects.Get());
    }

    // Возвращает объект страхования по ID или 404, если запись не найдена
    [HttpGet("{id:int}")]
    public ActionResult<Object> Get(int id)
    {
        var item = DAO.Instance.Objects.Get(id);
        if (item == null) return NotFound(new { error = $"Объект страхования с ID {id} не найден." });
        return Ok(item);
    }

    // Добавляет новый объект страхования и возвращает 201 с ссылкой на созданную запись
    [HttpPost]
    public IActionResult Post(Object item)
    {
        DAO.Instance.Objects.Post(item);
        return CreatedAtAction(nameof(Get), new { id = item.Object_id }, item);
    }

    // Полностью обновляет данные объекта страхования по ID
    [HttpPut("{id:int}")]
    public IActionResult Put(int id, Object item)
    {
        var existing = DAO.Instance.Objects.Get(id);
        if (existing == null) return NotFound(new { error = $"Объект страхования с ID {id} не найден." });

        DAO.Instance.Objects.Put(id, item);
        return NoContent();
    }

    // Удаляет объект страхования по ID
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var existing = DAO.Instance.Objects.Get(id);
        if (existing == null) return NotFound(new { error = $"Объект страхования с ID {id} не найден." });

        DAO.Instance.Objects.Delete(id);
        return NoContent();
    }

    // Ищет объект по идентификатору (VIN, госномер, кадастровый номер)
    [HttpGet("by-identifier")]
    public ActionResult<Object> GetByIdentifier(string identifier)
    {
        var item = DAO.Instance.Objects.GetByIdentifier(identifier);
        if (item == null) return NotFound(new { error = $"Объект страхования с идентификатором {identifier} не найден." });
        return Ok(item);
    }

    // Возвращает все объекты страхования указанной категории
    [HttpGet("by-type/{typeOfObjectId:int}")]
    public ActionResult<List<Object>> GetByTypeId(int typeOfObjectId)
    {
        return Ok(DAO.Instance.Objects.GetByTypeId(typeOfObjectId));
    }
}
