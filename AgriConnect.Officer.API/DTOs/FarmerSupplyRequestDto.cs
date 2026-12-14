
namespace AgriConnect.Officer.API.DTOs
{
    public class FarmerSupplyRequestDto
    {
        public int Id { get; set; }

        public string FarmerId { get; set; } = string.Empty;

        public string ItemName { get; set; } = string.Empty;

        public decimal Quantity { get; set; }

        public string DeliveryLocation { get; set; } = string.Empty;

        public DateTime PreferredDate { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
