namespace WebApplication38.Models
{
    public class Equipment
    {
        public int Id { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string SerialNumber { get; set; } = string.Empty;
        public decimal PricePerDay { get; set; }
        public bool IsRented { get; set; }
        public string Renter { get; set; } = "";
        public int RentalDays { get; set; }
    }
}
