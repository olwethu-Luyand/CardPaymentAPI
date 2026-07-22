using System.ComponentModel.DataAnnotations;

namespace PaymentSystem.Models;

public class TravelAdvance
{
    [Key]
    public int TravelAdvanceId { get; set; }

    public int BusCardId { get; set; }

    public decimal AdvanceAmount { get; set; }

    public decimal ServiceFee { get; set; } = 5.00m;

    public decimal OutstandingAmount { get; set; }

    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;

    public DateTime? RepaidAt { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Active";
}