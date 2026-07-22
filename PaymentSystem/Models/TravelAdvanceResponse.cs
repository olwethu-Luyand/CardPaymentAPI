namespace PaymentSystem.Models;

public class TravelAdvanceResponse
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public decimal OneWayFare { get; set; }

    public decimal ReturnTripCost { get; set; }

    public decimal CurrentBalance { get; set; }

    public decimal AdvanceAmount { get; set; }

    public decimal ServiceFee { get; set; }

    public decimal TotalRepayment { get; set; }

    public decimal NewBalance { get; set; }
}