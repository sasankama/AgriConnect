
using System.Security.Cryptography;
using System.Text;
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
        private readonly IConfiguration _configuration;

        public OfficerVerificationsController(
            OfficerDbContext context,
            FarmerApiService farmerApiService,
            SupplierApiService supplierApiService,
            IConfiguration configuration)
        {
            _context = context;
            _farmerApiService = farmerApiService;
            _supplierApiService = supplierApiService;
            _configuration = configuration;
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

        [HttpGet("farmer-requests")]
        public async Task<IActionResult> GetFarmerRequests()
        {
            var requests = await _farmerApiService.GetSupplyRequestsAsync();
            return Ok(requests);
        }

        [HttpGet("supplier-quotations")]
        public async Task<IActionResult> GetSupplierQuotations()
        {
            var quotations = await _supplierApiService.GetQuotationsAsync();
            return Ok(quotations);
        }

        // PUT: api/OfficerVerifications/5/admin-change
        [HttpPut("{id:int}/admin-change")]
        public async Task<IActionResult> AdminChange(
            int id,
            [FromBody] AdminDecisionChangeDto request)
        {
            var configuredKey = _configuration["ApiSettings:AdminApiKey"];
            var suppliedKey = Request.Headers["X-Admin-Api-Key"].ToString();

            if (string.IsNullOrWhiteSpace(configuredKey) ||
                string.IsNullOrWhiteSpace(suppliedKey) ||
                !CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(configuredKey),
                    Encoding.UTF8.GetBytes(suppliedKey)))
            {
                return Unauthorized();
            }

            if (request.NewStatus != "Approved" &&
                request.NewStatus != "Rejected")
                return BadRequest("Status must be Approved or Rejected.");

            if (string.IsNullOrWhiteSpace(request.AdminId) ||
                string.IsNullOrWhiteSpace(request.Reason))
                return BadRequest("Admin ID and reason are required.");

            var verification = await _context.OfficerVerifications.FindAsync(id);

            if (verification == null)
                return NotFound("Officer verification not found.");

            if (verification.Status != "Approved" &&
                verification.Status != "Rejected")
                return Conflict("Only finalized decisions can be changed.");

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            var history = new OfficerDecisionHistory
            {
                OfficerVerificationId = verification.Id,
                PreviousStatus = verification.Status,
                NewStatus = request.NewStatus,
                PreviousSupplierQuotationId = verification.SupplierQuotationId,
                NewSupplierQuotationId = verification.SupplierQuotationId,
                PreviousRemarks = verification.Remarks,
                NewRemarks = request.Remarks,
                ChangedByAdminId = request.AdminId,
                ChangeReason = request.Reason,
                ChangedAt = DateTime.UtcNow
            };

            verification.Status = request.NewStatus;
            verification.Remarks = request.Remarks;
            verification.VerifiedAt = DateTime.UtcNow;

            _context.OfficerDecisionHistories.Add(history);

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return Ok(new
            {
                message = "Decision successfully changed.",
                verification
            });
        }
    }

    public class AdminDecisionChangeDto
    {
        public string NewStatus { get; set; } = string.Empty;
        public string AdminId { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string? Remarks { get; set; }
    }
}
