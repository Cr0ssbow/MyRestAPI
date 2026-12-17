using Microsoft.AspNetCore.Mvc;
using MyRestAPI.API.Singleton;
using MyRestAPI.Common.DB.Entity;

namespace MyRestAPI.API.API_Endpoints;

// Эндпоинты для работы с видами и тарифами страхования
[ApiController]
[Route("[controller]")]
public class Endpoints_InsuranceTypes : ControllerBase
{
    // Возвращает список всех видов страхования
    [HttpGet]
    public ActionResult<List<Type_of_insurance>> Get()
    {
        return Ok(DAO.Instance.InsuranceTypes.Get());
    }

    // Возвращает вид страхования по ID или 404, если запись не найдена
    [HttpGet("{id:int}")]
    public ActionResult<Type_of_insurance> Get(int id)
    {
        var item = DAO.Instance.InsuranceTypes.Get(id);
        if (item == null) return NotFound(new { error = $"Вид страхования с ID {id} не найден." });
        return Ok(item);
    }

    // Добавляет новый вид страхования и возвращает 201 с ссылкой на созданную запись
    [HttpPost]
    public IActionResult Post(Type_of_insurance item)
    {
        DAO.Instance.InsuranceTypes.Post(item);
        return CreatedAtAction(nameof(Get), new { id = item.Type_id }, item);
    }

    // Полностью обновляет вид страхования по ID
    [HttpPut("{id:int}")]
    public IActionResult Put(int id, Type_of_insurance item)
    {
        var existing = DAO.Instance.InsuranceTypes.Get(id);
        if (existing == null) return NotFound(new { error = $"Вид страхования с ID {id} не найден." });

        DAO.Instance.InsuranceTypes.Put(id, item);
        return NoContent();
    }

    // Удаляет вид страхования по ID
    [HttpDelete("{id:int}")]
    public IActionResult Delete(int id)
    {
        var existing = DAO.Instance.InsuranceTypes.Get(id);
        if (existing == null) return NotFound(new { error = $"Вид страхования с ID {id} не найден." });

        DAO.Instance.InsuranceTypes.Delete(id);
        return NoContent();
    }
}
