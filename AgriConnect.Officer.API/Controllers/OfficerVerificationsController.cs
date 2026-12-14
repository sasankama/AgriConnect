
using AgriConnect.Officer.API.Data;
using AgriConnect.Officer.API.Models;
using AgriConnect.Officer.API.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AgriConnect.Officer.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class OfficerVerificationsController : ControllerBase
	{
		private readonly OfficerDbContext _context;
		private readonly FarmerApiService _farmerApiService;
		private readonly SupplierApiService _supplierApiService;

		public OfficerVerificationsController(
			OfficerDbContext context,
			FarmerApiService farmerApiService,
			SupplierApiService supplierApiService)
		{
			_context = context;
			_farmerApiService = farmerApiService;
			_supplierApiService = supplierApiService;
		}

		// GET: api/OfficerVerifications
		[HttpGet]
		public async Task<ActionResult<IEnumerable<OfficerVerification>>> GetAll()
		{
			return await _context.OfficerVerifications.ToListAsync();
		}

		// GET: api/OfficerVerifications/5
		[HttpGet("{id:int}")]
		public async Task<ActionResult<OfficerVerification>> GetById(int id)
		{
			var verification = await _context.OfficerVerifications.FindAsync(id);

			if (verification == null)
				return NotFound();

			return verification;
		}

		// POST: api/OfficerVerifications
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

		// PUT: api/OfficerVerifications/5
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

		// DELETE: api/OfficerVerifications/5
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

		// GET: api/OfficerVerifications/farmer-requests
		[HttpGet("farmer-requests")]
		public async Task<IActionResult> GetFarmerRequests()
		{
			var requests = await _farmerApiService.GetSupplyRequestsAsync();

			return Ok(requests);
		}

		// GET: api/OfficerVerifications/supplier-quotations
		[HttpGet("supplier-quotations")]
		public async Task<IActionResult> GetSupplierQuotations()
		{
			var quotations = await _supplierApiService.GetQuotationsAsync();

			return Ok(quotations);
		}
	}
}
