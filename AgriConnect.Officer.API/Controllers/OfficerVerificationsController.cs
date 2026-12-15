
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

        [HttpGet("decision-history")]
        public async Task<IActionResult> GetDecisionHistory(CancellationToken cancellationToken)
        {
            if (!IsValidDecisionHistoryRequest())
                return Unauthorized();

            var history = await _context.OfficerDecisionHistories
                .AsNoTracking()
                .OrderByDescending(entry => entry.ChangedAt)
                .ToListAsync(cancellationToken);

            return Ok(history);
        }

        [HttpPost]
        public async Task<ActionResult<OfficerVerification>> Create(
            OfficerVerification verification)
        {
            if (!IsValidInternalRequest())
                return Unauthorized();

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
            if (!IsValidInternalRequest())
                return Unauthorized();

            if (id != verification.Id)
                return BadRequest();

            _context.Entry(verification).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            if (!IsValidInternalRequest())
                return Unauthorized();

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

        [HttpPost("supply-request/{id:int}/decision")]
        public async Task<IActionResult> DecideSupplyRequest(
            int id,
            [FromBody] DTOs.InitialOfficerDecisionDto request)
        {
            if (!IsValidInternalRequest())
                return Unauthorized();

            if (!TryGetInternalOfficerId(out var officerId))
                return BadRequest("An internal Officer identity is required.");

            var sourceRequest = await _farmerApiService.GetSupplyRequestByIdAsync(id);
            if (sourceRequest is null)
                return NotFound("Farmer supply request not found.");

            if (await _context.OfficerVerifications.AnyAsync(verification =>
                    verification.SupplyRequestId == id &&
                    verification.SupplierQuotationId == null))
            {
                return Conflict("A decision already exists for this farmer supply request.");
            }

            return await SaveInitialDecisionAsync(
                new OfficerVerification
                {
                    SupplyRequestId = id,
                    SupplierQuotationId = null,
                    OfficerId = officerId,
                    Status = request.Status,
                    Remarks = request.Remarks?.Trim(),
                    VerifiedAt = DateTime.UtcNow
                });
        }

        [HttpPost("supplier-quotation/{id:int}/decision")]
        public async Task<IActionResult> DecideSupplierQuotation(
            int id,
            [FromBody] DTOs.InitialOfficerDecisionDto request)
        {
            if (!IsValidInternalRequest())
                return Unauthorized();

            if (!TryGetInternalOfficerId(out var officerId))
                return BadRequest("An internal Officer identity is required.");

            var quotation = await _supplierApiService.GetQuotationByIdAsync(id);
            if (quotation is null)
                return NotFound("Supplier quotation not found.");

            if (await _context.OfficerVerifications.AnyAsync(verification =>
                    verification.SupplierQuotationId == id))
            {
                return Conflict("A decision already exists for this supplier quotation.");
            }

            return await SaveInitialDecisionAsync(
                new OfficerVerification
                {
                    SupplyRequestId = quotation.SupplyRequestId,
                    SupplierQuotationId = id,
                    OfficerId = officerId,
                    Status = request.Status,
                    Remarks = request.Remarks?.Trim(),
                    VerifiedAt = DateTime.UtcNow
                });
        }

        private async Task<IActionResult> SaveInitialDecisionAsync(OfficerVerification verification)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.OfficerVerifications.Add(verification);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return CreatedAtAction(nameof(GetById), new { id = verification.Id }, verification);
            }
            catch (DbUpdateException)
            {
                await transaction.RollbackAsync();
                return Conflict("A decision already exists for this source record.");
            }
        }

        private bool IsValidDecisionHistoryRequest()
        {
            var configuredSecret = _configuration["ApiSettings:InternalDecisionHistorySecret"];
            var suppliedSecret = Request.Headers["X-Internal-Decision-History-Key"].ToString();

            if (string.IsNullOrWhiteSpace(configuredSecret) ||
                string.IsNullOrWhiteSpace(suppliedSecret))
            {
                return false;
            }

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(configuredSecret),
                Encoding.UTF8.GetBytes(suppliedSecret));
        }

        private bool IsValidInternalRequest()
        {
            var configuredSecret = _configuration["ApiSettings:InternalDecisionSecret"];
            var suppliedSecret = Request.Headers["X-Internal-Api-Key"].ToString();

            if (string.IsNullOrWhiteSpace(configuredSecret) ||
                string.IsNullOrWhiteSpace(suppliedSecret))
            {
                return false;
            }

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(configuredSecret),
                Encoding.UTF8.GetBytes(suppliedSecret));
        }

        private bool TryGetInternalOfficerId(out string officerId)
        {
            officerId = Request.Headers["X-Internal-Officer-Id"].ToString().Trim();
            return !string.IsNullOrWhiteSpace(officerId);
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
