using Microsoft.AspNetCore.Mvc;
using AgriConnect.Officer.API.Services;

namespace AgriConnect.Officer.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExternalQuotationsController : ControllerBase
    {
        private readonly SupplierApiService _supplierApiService;

        public ExternalQuotationsController(SupplierApiService supplierApiService)
        {
            _supplierApiService = supplierApiService;
        }

        // GET: api/ExternalQuotations
        [HttpGet]
        public async Task<IActionResult> GetQuotations()
        {
            try
            {
                var quotations = await _supplierApiService.GetQuotationsAsync();
                return Ok(quotations);
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    message = "Unable to retrieve quotations from Supplier API.",
                    error = ex.Message
                });
            }
        }

        // GET: api/ExternalQuotations/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetQuotationById(int id)
        {
            try
            {
                var quotation = await _supplierApiService.GetQuotationByIdAsync(id);

                if (quotation == null)
                {
                    return NotFound();
                }

                return Ok(quotation);
            }
            catch (HttpRequestException ex)
            {
                return StatusCode(502, new
                {
                    message = "Unable to retrieve the quotation from Supplier API.",
                    error = ex.Message
                });
            }
        }
    }
}