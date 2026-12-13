using Microsoft.AspNetCore.Mvc;
using AgriConnect.Officer.API.Services;

namespace AgriConnect.Officer.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExternalRequestsController : ControllerBase
    {
        private readonly FarmerApiService _farmerApiService;

        public ExternalRequestsController(FarmerApiService farmerApiService)
        {
            _farmerApiService = farmerApiService;
        }

        // GET: api/ExternalRequests
        [HttpGet]
        public async Task<IActionResult> GetSupplyRequests()
        {
            try
            {
                var requests = await _farmerApiService.GetSupplyRequestsAsync();
                return Ok(requests);
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    message = "Unable to retrieve supply requests from Farmer API.",
                    error = ex.Message
                });
            }
        }

        // GET: api/ExternalRequests/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetSupplyRequestById(int id)
        {
            try
            {
                var request = await _farmerApiService.GetSupplyRequestByIdAsync(id);

                if (request == null)
                {
                    return NotFound();
                }

                return Ok(request);
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    message = "Unable to retrieve the supply request from Farmer API.",
                    error = ex.Message
                });
            }
        }
    }
}