
using AgriConnect.Officer.API.Data;
using AgriConnect.Officer.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.Officer.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class OfficerVerificationsController : ControllerBase
	{
		private readonly OfficerDbContext _context;

		public OfficerVerificationsController(OfficerDbContext context)
		{
			_context = context;
		}

		[HttpGet]
		public async Task<ActionResult<IEnumerable<OfficerVerification>>> GetAll()
		{
			return await _context.OfficerVerifications.ToListAsync();
		}

		[HttpGet("{id:int}")]
		public async Task<ActionResult<OfficerVerification>> GetById(int id)
		{
			var verification = await _context.OfficerVerifications.FindAsync(id);

			if (verification == null)
				return NotFound();

			return verification;
		}

		[HttpPost]
		public async Task<ActionResult<OfficerVerification>> Create(
			OfficerVerification verification)
		{
			_context.OfficerVerifications.Add(verification);
			await _context.SaveChangesAsync();

			return CreatedAtAction(
				nameof(GetById),
				new { id = verification.Id },
				verification);
		}

		[HttpPut("{id:int}")]
		public async Task<IActionResult> Update(
			int id, OfficerVerification verification)
		{
			if (id != verification.Id)
				return BadRequest();

			_context.Entry(verification).State = EntityState.Modified;

			await _context.SaveChangesAsync();

			return NoContent();
		}

		[HttpDelete("{id:int}")]
		public async Task<IActionResult> Delete(int id)
		{
			var verification = await _context.OfficerVerifications.FindAsync(id);

			if (verification == null)
				return NotFound();

			_context.OfficerVerifications.Remove(verification);
			await _context.SaveChangesAsync();

			return NoContent();
		}
	}
}
