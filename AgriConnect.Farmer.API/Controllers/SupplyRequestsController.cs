
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AgriConnect.Farmer.API.Data;
using AgriConnect.Farmer.API.Models;

namespace AgriConnect.Farmer.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class SupplyRequestsController : ControllerBase
    {
        private readonly FarmerDbContext _context;

        public SupplyRequestsController(FarmerDbContext context)
        {
            _context = context;
        }

        // GET: api/SupplyRequests
        [HttpGet]
        public async Task<ActionResult<IEnumerable<SupplyRequest>>> GetSupplyRequests()
        {
            return await _context.SupplyRequests.ToListAsync();
        }

        // GET: api/SupplyRequests/5
        [HttpGet("{id}")]
        public async Task<ActionResult<SupplyRequest>> GetSupplyRequest(int id)
        {
            var supplyRequest = await _context.SupplyRequests.FindAsync(id);

            if (supplyRequest == null)
            {
                return NotFound();
            }

            return supplyRequest;
        }

        // POST: api/SupplyRequests
        [HttpPost]
        public async Task<ActionResult<SupplyRequest>> CreateSupplyRequest(SupplyRequest supplyRequest)
        {
            _context.SupplyRequests.Add(supplyRequest);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetSupplyRequest),
                new { id = supplyRequest.Id },
                supplyRequest);
        }

        // PUT: api/SupplyRequests/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateSupplyRequest(int id, SupplyRequest supplyRequest)
        {
            if (id != supplyRequest.Id)
            {
                return BadRequest();
            }

            _context.Entry(supplyRequest).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.SupplyRequests.AnyAsync(e => e.Id == id))
                {
                    return NotFound();
                }

                throw;
            }

            return NoContent();
        }

        // DELETE: api/SupplyRequests/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSupplyRequest(int id)
        {
            var supplyRequest = await _context.SupplyRequests.FindAsync(id);

            if (supplyRequest == null)
            {
                return NotFound();
            }

            _context.SupplyRequests.Remove(supplyRequest);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
