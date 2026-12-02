using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebApplication38.Models;
using WebApplication38.Storage;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace WebApplication38.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class EquipmentController : ControllerBase
    {
        [HttpGet]
        public IActionResult GetAll()
        {
            var items = EquipmentStorage.Load();
            return Ok(ApiResponse<List<Equipment>>
                .Ok(items, "Список оборудования получен"));
        }

        [HttpGet("{id:int}")]
        public IActionResult GetById(int id)
        {
            var res = EquipmentStorage.Load()
                .FirstOrDefault(x => x.Id == id);

            if (res == null)
                return NotFound(ApiResponse<Equipment>
                    .Fail("Оборудование не найдено"));
            return Ok(ApiResponse<Equipment>.Ok(res, "Оборудование найдено"));
        }

        [HttpGet("available")]
        public IActionResult AvailableEqs()
        {
            var res = EquipmentStorage.Load()
                .Where(x => x.IsRented == false).ToList();

            if (res == null)
                return NotFound(ApiResponse<Equipment>
                    .Fail("Оборудование не найдено"));
            return Ok(ApiResponse<List<Equipment>>.Ok(res, "Оборудование найдено"));
        }

        [HttpGet("rented")]
        public IActionResult RentedEqs()
        {
            var res = EquipmentStorage.Load()
                .Where(x => x.IsRented == true).ToList();

            if (res == null)
                return NotFound(ApiResponse<Equipment>
                    .Fail("Оборудование не найдено"));
            return Ok(ApiResponse<List<Equipment>>.Ok(res, "Оборудование найдено"));
        }

        [HttpGet("search")]
        public IActionResult SearchByCategory([FromQuery] string category)
        {
            var res = EquipmentStorage.Load()
                .Where(x => x.Category.Equals(category, StringComparison.OrdinalIgnoreCase)).ToList();

            if (res == null)
                return Ok(ApiResponse<List<Equipment>>
                    .Ok(res, "Оборудование не найдено"));
            return Ok(ApiResponse<List<Equipment>>.Ok(res, "Оборудование найдено"));
        }

        [HttpGet("filter")]
        public IActionResult SearchByMPrice([FromQuery] int maxPrice)
        {
            var res = EquipmentStorage.Load()
                .Where(x => x.PricePerDay <= maxPrice).ToList();

            if (res == null)
                return Ok(ApiResponse<List<Equipment>>
                    .Ok(res, "Оборудование не найдено"));
            return Ok(ApiResponse<List<Equipment>>.Ok(res, "Оборудование найдено"));
        }

        [HttpPost]
        public IActionResult regEq([FromBody] Equipment eq)
        {
            var eqs = EquipmentStorage.Load();

            if (string.IsNullOrWhiteSpace(eq.Title) ||
                string.IsNullOrWhiteSpace(eq.Category) ||
                string.IsNullOrWhiteSpace(eq.SerialNumber) ||
                eq.PricePerDay <= 0)
                return BadRequest(ApiResponse<Equipment>
                    .Fail("Некорректно введены данные ИЛИ Не все поля заполнены"));

            if (eqs.Any(x => x.SerialNumber == eq.SerialNumber))
                return Conflict(ApiResponse<Equipment>
                    .Fail("Такой серийный номер уже есть"));

            eq.Id = eqs.Count == 0 ? 1 : eqs.Max(x => x.Id) + 1;
            eq.IsRented = false;
            eq.Renter = "";
            eq.RentalDays = 0;
            eqs.Add(eq);
            EquipmentStorage.Save(eqs);

            return Created($"/api/equipment/{eq.Id}",
                ApiResponse<Equipment>.Ok(eq, "Устройство добавлено"));
        }

        [HttpPut("{id}")]
        public IActionResult ChangeEq(int id, [FromBody] Equipment updated)
        {
            var eqs = EquipmentStorage.Load();
            var eq = eqs.FirstOrDefault(x  => x.Id == id);

            if (eq == null)
                return NotFound(ApiResponse<Equipment>
                    .Fail("Устройство не найдено"));
            if (eq.IsRented == true)
                return Conflict(ApiResponse<Equipment>
                    .Fail("УСтройство арендовано"));

            if (string.IsNullOrWhiteSpace(updated.Title) ||
                string.IsNullOrWhiteSpace(updated.Category) ||
                string.IsNullOrWhiteSpace(updated.SerialNumber) ||
                updated.PricePerDay <= 0)
                return BadRequest(ApiResponse<Equipment>
                    .Fail("Некорректно введены данные ИЛИ Не все поля заполнены"));

            eq.Title = updated.Title;
            eq.Category = updated.Category;
            eq.SerialNumber = updated.SerialNumber;
            eq.PricePerDay = updated.PricePerDay;
            EquipmentStorage.Save(eqs);

            return Ok(ApiResponse<Equipment>
                    .Ok(eq, "Устройство изменено"));
        }

        [HttpDelete("{id:int}")]
        public IActionResult DeleteEq(int id)
        {
            var eqs = EquipmentStorage.Load();
            var eq = eqs.FirstOrDefault(x => x.Id == id);

            if (eq == null)
                return NotFound(ApiResponse<Equipment>
                    .Fail("Устройство не найдено"));
            if (eq.IsRented == true)
                return Conflict(ApiResponse<Equipment>
                    .Fail("Устройство арендовано"));

            eqs.Remove(eq);
            EquipmentStorage.Save(eqs);
            return NoContent();
        }

        //------

        [HttpPost("{id}/rent")]
        public IActionResult RentEq(int id, [FromBody] RentRequest rentReq)
        {
            var eqs = EquipmentStorage.Load();
            var eq = eqs.FirstOrDefault(x => x.Id == id);

            if (eq == null)
                return NotFound(ApiResponse<Equipment>
                    .Fail("Устройство не найдено"));
            if (eq.IsRented == true)
                return Conflict(ApiResponse<Equipment>
                    .Fail("Устройство уже арендовано"));

            if (string.IsNullOrEmpty(rentReq.Renter) ||
                0 > rentReq.Days || rentReq.Days > 31)
                return BadRequest(ApiResponse<Equipment>
                    .Fail("Некорректно введены данные ИЛИ Не все поля заполнены"));

            eq.Renter = rentReq.Renter;
            eq.RentalDays = rentReq.Days;
            eq.IsRented = true;
            EquipmentStorage.Save(eqs);

            var obj = new
            {
                title = eq.Title,
                renter = eq.Renter,
                rentalDays = eq.RentalDays,
                cost = eq.PricePerDay * eq.RentalDays,
            };

            return Ok(ApiResponse<object>
                .Ok(obj, "Устройство арендовано"));
        }

        [HttpPost("{id}/return")]
        public IActionResult ReturnEq(int id)
        {
            var eqs = EquipmentStorage.Load();
            var eq = eqs.FirstOrDefault(x => x.Id == id);

            if (eq == null)
                return NotFound(ApiResponse<Equipment>
                    .Fail("Устройство не найдено"));
            if (eq.IsRented == false)
                return Conflict(ApiResponse<Equipment>
                    .Fail("Устройство не в аренде"));

            eq.IsRented = false;
            eq.Renter = string.Empty;
            eq.RentalDays = 0;
            EquipmentStorage.Save(eqs);

            return Ok(ApiResponse<Equipment>
                .Ok(null, "Устройство возвращено"));
        }

        [HttpGet("statistics")]
        public IActionResult GetStats()
        {
            var eqs = EquipmentStorage.Load();

            int Count = eqs.Count();

            int CountFree = eqs.Count(x => x.IsRented == false);
            int CountRented = eqs.Count(x => x.IsRented == true);

            decimal AvrPrice = eqs.Average(x => x.PricePerDay);

            string? Name = eqs
                .Where(x => x.IsRented == false)
                .MaxBy(x => x.PricePerDay)?
                .Title;

            decimal All = eqs
                .Where(x => x.IsRented == true)
                .Sum(x => x.PricePerDay * x.RentalDays);

            var stats = new
            {
                allEqs = Count,
                freeEqs = CountFree,
                rentedEqs = CountRented,
                averagePrice = AvrPrice,
                FreeAndExpensive = Name,
                AllPrice = All,
            };

            return Ok(ApiResponse<object>
                .Ok(stats, "Статистика отправлена"));
        }

    }
}
