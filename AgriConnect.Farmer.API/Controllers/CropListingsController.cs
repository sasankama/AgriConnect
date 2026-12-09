
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AgriConnect.Farmer.API.Data;
using AgriConnect.Farmer.API.Models;

namespace AgriConnect.Farmer.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CropListingsController : ControllerBase
    {
        private readonly FarmerDbContext _context;

        public CropListingsController(FarmerDbContext context)
        {
            _context = context;
        }

        // GET: api/CropListings
        [HttpGet]
        public async Task<ActionResult<IEnumerable<CropListing>>> GetCropListings()
        {
            return await _context.CropListings.ToListAsync();
        }

        // GET: api/CropListings/5
        [HttpGet("{id}")]
        public async Task<ActionResult<CropListing>> GetCropListing(int id)
        {
            var cropListing = await _context.CropListings.FindAsync(id);

            if (cropListing == null)
            {
                return NotFound();
            }

            return cropListing;
        }

        // POST: api/CropListings
        [HttpPost]
        public async Task<ActionResult<CropListing>> CreateCropListing(CropListing cropListing)
        {
            _context.CropListings.Add(cropListing);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetCropListing),
                new { id = cropListing.Id },
                cropListing);
        }

        // PUT: api/CropListings/5
        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCropListing(int id, CropListing cropListing)
        {
            if (id != cropListing.Id)
            {
                return BadRequest();
            }

            _context.Entry(cropListing).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!await _context.CropListings.AnyAsync(e => e.Id == id))
                {
                    return NotFound();
                }

                throw;
            }

            return NoContent();
        }

        // DELETE: api/CropListings/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCropListing(int id)
        {
            var cropListing = await _context.CropListings.FindAsync(id);

            if (cropListing == null)
            {
                return NotFound();
            }

            _context.CropListings.Remove(cropListing);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
