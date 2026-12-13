
namespace AgriConnect.Officer.API.DTOs
{
    public class SupplierQuotationDto
    {
        public int Id { get; set; }

        public string SupplierId { get; set; } = string.Empty;

        public int SupplyRequestId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public decimal Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal TotalPrice { get; set; }

        public DateTime QuotationDate { get; set; }

        public string Status { get; set; } = "Pending";
    }
}
