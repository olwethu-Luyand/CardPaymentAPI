using System.ComponentModel.DataAnnotations;

namespace PaymentSystem.Models;

public class CardTransaction
{
    [Key]
    public int CardTransactionId { get; set; }

    public int BusCardId { get; set; }

    public int? TravelAdvanceId { get; set; }

    public decimal Amount { get; set; }

    [Required]
    [MaxLength(30)]
    public string TransactionType { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = "Successful";

    [Required]
    [MaxLength(50)]
    public string Reference { get; set; } = string.Empty;

    public decimal BalanceAfter { get; set; }

    [MaxLength(200)]
    public string Description { get; set; } = string.Empty;

    public DateTime TransactionDate { get; set; } = DateTime.UtcNow;
}