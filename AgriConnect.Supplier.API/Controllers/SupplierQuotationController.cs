using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AgriConnect.Supplier.API.Data;
using AgriConnect.Supplier.API.Models;

namespace AgriConnect.Supplier.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SupplierQuotationController : ControllerBase
    {
        private readonly SupplierDbContext _context;

        public SupplierQuotationController(SupplierDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            return Ok(await _context.SupplierQuotations.ToListAsync());
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var quotation = await _context.SupplierQuotations.FindAsync(id);

            if (quotation == null)
                return NotFound();

            return Ok(quotation);
        }

        [HttpPost]
        public async Task<IActionResult> Create(SupplierQuotation quotation)
        {
            _context.SupplierQuotations.Add(quotation);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById),
                new { id = quotation.Id }, quotation);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, SupplierQuotation quotation)
        {
            if (id != quotation.Id)
                return BadRequest();

            _context.Entry(quotation).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var quotation = await _context.SupplierQuotations.FindAsync(id);

            if (quotation == null)
                return NotFound();

            _context.SupplierQuotations.Remove(quotation);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}