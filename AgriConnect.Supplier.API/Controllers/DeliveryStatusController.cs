using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AgriConnect.Supplier.API.Data;
using AgriConnect.Supplier.API.Models;

namespace AgriConnect.Supplier.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DeliveryStatusController : ControllerBase
    {
        private readonly SupplierDbContext _context;

        public DeliveryStatusController(SupplierDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _context.DeliveryStatuses.ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var delivery = await _context.DeliveryStatuses.FindAsync(id);

            if (delivery == null)
                return NotFound();

            return Ok(delivery);
        }

        [HttpPost]
        public async Task<IActionResult> Create(DeliveryStatus delivery)
        {
            _context.DeliveryStatuses.Add(delivery);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById),
                new { id = delivery.Id }, delivery);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, DeliveryStatus delivery)
        {
            if (id != delivery.Id)
                return BadRequest();

            _context.Entry(delivery).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var delivery = await _context.DeliveryStatuses.FindAsync(id);

            if (delivery == null)
                return NotFound();

            _context.DeliveryStatuses.Remove(delivery);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}