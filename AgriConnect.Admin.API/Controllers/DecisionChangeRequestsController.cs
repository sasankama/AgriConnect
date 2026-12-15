
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using AgriConnect.Admin.API.Data;
using AgriConnect.Admin.API.Models;
using AgriConnect.Admin.API.Services;

namespace AgriConnect.Admin.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DecisionChangeRequestsController : ControllerBase
    {
        private readonly AdminDbContext _context;
        private readonly OfficerApiService _officerApiService;
        private readonly IConfiguration _configuration;

        public DecisionChangeRequestsController(
            AdminDbContext context,
            OfficerApiService officerApiService,
            IConfiguration configuration)
        {
            _context = context;
            _officerApiService = officerApiService;
            _configuration = configuration;
        }

        [HttpGet]
        public async Task<IActionResult> GetAllRequests()
        {
            var requests = await _context.DecisionChangeRequests
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return Ok(requests);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetRequest(int id)
        {
            var request = await _context.DecisionChangeRequests
                .FindAsync(id);

            if (request == null)
                return NotFound("Decision change request not found.");

            return Ok(request);
        }

        [HttpPost]
        public async Task<IActionResult> CreateRequest(
            DecisionChangeRequest request)
        {
            if (request.OfficerVerificationId <= 0)
                return BadRequest("Valid Officer Verification ID is required.");

            if (string.IsNullOrWhiteSpace(request.OfficerId))
                return BadRequest("Officer ID is required.");

            if (request.RequestedStatus != "Approved" &&
                request.RequestedStatus != "Rejected")
                return BadRequest("Requested status must be Approved or Rejected.");

            if (string.IsNullOrWhiteSpace(request.Reason))
                return BadRequest("Reason is required.");

            request.Id = 0;
            request.AdminStatus = "Pending";
            request.ReviewedBy = null;
            request.AdminRemarks = null;
            request.CreatedAt = DateTime.UtcNow;
            request.ReviewedAt = null;

            _context.DecisionChangeRequests.Add(request);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetRequest),
                new { id = request.Id },
                request);
        }

        [HttpPut("{id:int}/review")]
        public async Task<IActionResult> ReviewRequest(
            int id,
            [FromBody] AdminReviewDto review)
        {
            var configuredSecret = _configuration["ApiSettings:InternalAdminReviewSecret"];
            var suppliedSecret = Request.Headers["X-Internal-Admin-Review-Key"].ToString();
            if (string.IsNullOrWhiteSpace(configuredSecret) ||
                string.IsNullOrWhiteSpace(suppliedSecret) ||
                !CryptographicOperations.FixedTimeEquals(
                    Encoding.UTF8.GetBytes(configuredSecret),
                    Encoding.UTF8.GetBytes(suppliedSecret)))
            {
                return Unauthorized();
            }

            var request = await _context.DecisionChangeRequests
                .FindAsync(id);

            if (request == null)
                return NotFound("Decision change request not found.");

            if (request.AdminStatus != "Pending")
                return Conflict("This request has already been reviewed.");

            if (review.Status != "Approved" &&
                review.Status != "Rejected")
                return BadRequest("Admin status must be Approved or Rejected.");

            if (string.IsNullOrWhiteSpace(review.AdminId))
                return BadRequest("Admin ID is required.");

            // If approved, first ask Officer API to apply the change.
            if (review.Status == "Approved")
            {
                try
                {
                    var success = await _officerApiService.ApplyDecisionChangeAsync(
                        request.OfficerVerificationId,
                        request.RequestedStatus,
                        review.AdminId,
                        request.Reason,
                        review.Remarks);

                    if (!success)
                    {
                        return StatusCode(
                            StatusCodes.Status502BadGateway,
                            "Officer API could not apply the decision change. Admin request remains Pending.");
                    }
                }
                catch (HttpRequestException)
                {
                    return StatusCode(
                        StatusCodes.Status502BadGateway,
                        "Could not communicate with Officer API. Admin request remains Pending.");
                }
            }

            // Record the review only after the Officer API succeeds,
            // or immediately when the Admin rejects the request.
            request.AdminStatus = review.Status;
            request.ReviewedBy = review.AdminId;
            request.AdminRemarks = review.Remarks;
            request.ReviewedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(request);
        }
    }

    public class AdminReviewDto
    {
        public string AdminId { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string? Remarks { get; set; }
    }
}
