using System.ComponentModel.DataAnnotations;

namespace PaymentSystem.Models;

public class BusCard
{
    [Key]
    public int BusCardId { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string CardNumber { get; set; } = string.Empty;

    public decimal Balance { get; set; }

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Active";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}