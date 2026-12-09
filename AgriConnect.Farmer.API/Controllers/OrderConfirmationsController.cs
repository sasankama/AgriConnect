
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AgriConnect.Farmer.API.Data;
using AgriConnect.Farmer.API.Models;

namespace AgriConnect.Farmer.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrderConfirmationsController : ControllerBase
    {
        private readonly FarmerDbContext _context;

        public OrderConfirmationsController(FarmerDbContext context)
        {
            _context = context;
        }

        // GET: api/OrderConfirmations
        [HttpGet]
        public async Task<ActionResult<IEnumerable<OrderConfirmation>>> GetOrderConfirmations()
        {
            return await _context.OrderConfirmations.ToListAsync();
        }

        // GET: api/OrderConfirmations/5
        [HttpGet("{id}")]
        public async Task<ActionResult<OrderConfirmation>> GetOrderConfirmation(int id)
        {
            var order = await _context.OrderConfirmations.FindAsync(id);

            if (order == null)
            {
                return NotFound();
            }

            return order;
        }

        // POST: api/OrderConfirmations
        [HttpPost]
        public async Task<ActionResult<OrderConfirmation>> CreateOrderConfirmation(
            OrderConfirmation order)
        {
            _context.OrderConfirmations.Add(order);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetOrderConfirmation),
                new { id = order.Id },
                order);
        }

        // PUT: api/OrderConfirmations/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateOrderConfirmation(
            int id, OrderConfirmation order)
        {
            if (id != order.Id)
            {
                return BadRequest();
            }

            _context.Entry(order).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.OrderConfirmations.AnyAsync(e => e.Id == id))
                {
                    return NotFound();
                }

                throw;
            }

            return NoContent();
        }

        // DELETE: api/OrderConfirmations/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteOrderConfirmation(int id)
        {
            var order = await _context.OrderConfirmations.FindAsync(id);

            if (order == null)
            {
                return NotFound();
            }

            _context.OrderConfirmations.Remove(order);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
