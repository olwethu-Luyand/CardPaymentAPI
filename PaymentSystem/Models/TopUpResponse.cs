namespace PaymentSystem.Models;

public class TopUpResponse
{
    public bool Success { get; set; }

    public string? Message { get; set; }

    public string? Reference { get; set; }

    public decimal TopUpAmount { get; set; }

    public decimal AdvanceDeducted { get; set; }

    public decimal ServiceFeeDeducted { get; set; }

    public decimal TotalDebtDeducted { get; set; }

    public decimal AmountAddedToBalance { get; set; }

    public decimal NewBalance { get; set; }

    public string? UserId { get; set; }
}
