using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AgriConnect.Supplier.API.Data;
using AgriConnect.Supplier.API.Models;

namespace AgriConnect.Supplier.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SupplierInventoryController : ControllerBase
    {
        private readonly SupplierDbContext _context;

        public SupplierInventoryController(SupplierDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _context.SupplierInventories.ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var item = await _context.SupplierInventories.FindAsync(id);

            if (item == null)
                return NotFound();

            return Ok(item);
        }

        [HttpPost]
        public async Task<IActionResult> Create(SupplierInventory item)
        {
            _context.SupplierInventories.Add(item);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById),
                new { id = item.Id }, item);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, SupplierInventory item)
        {
            if (id != item.Id)
                return BadRequest();

            _context.Entry(item).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var item = await _context.SupplierInventories.FindAsync(id);

            if (item == null)
                return NotFound();

            _context.SupplierInventories.Remove(item);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}