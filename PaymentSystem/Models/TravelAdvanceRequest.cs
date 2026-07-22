using System.ComponentModel.DataAnnotations;

namespace PaymentSystem.Models;

public class TravelAdvanceRequest
{
    [Required]
    public int BusCardId { get; set; }

    [Range(0.01, 1000)]
    public decimal OneWayFare { get; set; }
}