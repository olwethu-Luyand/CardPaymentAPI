using Microsoft.EntityFrameworkCore;
using PaymentSystem.Data;
using PaymentSystem.Models;

namespace PaymentSystem.Services;

public class TravelAdvanceService
{
    private const decimal ServiceFee = 5.00m;

    private readonly PaymentDbContext _context;

    public TravelAdvanceService(PaymentDbContext context)
    {
        _context = context;
    }

    public async Task<TravelAdvanceResponse> RequestAdvanceAsync(
        TravelAdvanceRequest request
    )
    {
        var card = await _context.BusCards
            .FirstOrDefaultAsync(card =>
                card.BusCardId == request.BusCardId);

        if (card == null)
        {
            return new TravelAdvanceResponse
            {
                Success = false,
                Message = "Bus card was not found."
            };
        }

        if (!string.Equals(
                card.Status,
                "Active",
                StringComparison.OrdinalIgnoreCase))
        {
            return new TravelAdvanceResponse
            {
                Success = false,
                Message = "Only active bus cards qualify for a travel advance."
            };
        }

        var existingAdvance = await _context.TravelAdvances
            .FirstOrDefaultAsync(advance =>
                advance.BusCardId == card.BusCardId &&
                advance.Status != "Repaid");

        if (existingAdvance != null)
        {
            return new TravelAdvanceResponse
            {
                Success = false,
                Message = "This bus card already has an outstanding travel advance."
            };
        }

        decimal returnTripCost = request.OneWayFare * 2;

        if (card.Balance >= returnTripCost)
        {
            return new TravelAdvanceResponse
            {
                Success = false,
                Message = "The current balance is already enough for two trips.",
                OneWayFare = request.OneWayFare,
                ReturnTripCost = returnTripCost,
                CurrentBalance = card.Balance,
                NewBalance = card.Balance
            };
        }

        decimal currentBalance = card.Balance;
        decimal advanceAmount = returnTripCost - currentBalance;
        decimal totalRepayment = advanceAmount + ServiceFee;

        await using var databaseTransaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var travelAdvance = new TravelAdvance
            {
                BusCardId = card.BusCardId,
                AdvanceAmount = advanceAmount,
                ServiceFee = ServiceFee,
                OutstandingAmount = totalRepayment,
                RequestedAt = DateTime.UtcNow,
                Status = "Active"
            };

            card.Balance += advanceAmount;

            _context.TravelAdvances.Add(travelAdvance);

            await _context.SaveChangesAsync();

            var cardTransaction = new CardTransaction
            {
                BusCardId = card.BusCardId,
                TravelAdvanceId = travelAdvance.TravelAdvanceId,
                Amount = advanceAmount,
                TransactionType = "TravelAdvanceCredit",
                Status = "Successful",
                Reference = GenerateReference(),
                BalanceAfter = card.Balance,
                Description =
                    "Travel advance credited for an outward and return trip.",
                TransactionDate = DateTime.UtcNow
            };

            _context.CardTransactions.Add(cardTransaction);

            await _context.SaveChangesAsync();
            await databaseTransaction.CommitAsync();

            return new TravelAdvanceResponse
            {
                Success = true,
                Message = "Return-trip travel advance approved.",
                OneWayFare = request.OneWayFare,
                ReturnTripCost = returnTripCost,
                CurrentBalance = currentBalance,
                AdvanceAmount = advanceAmount,
                ServiceFee = ServiceFee,
                TotalRepayment = totalRepayment,
                NewBalance = card.Balance
            };
        }
        catch
        {
            await databaseTransaction.RollbackAsync();
            throw;
        }
    }

    private static string GenerateReference()
    {
        return $"ADV-{Guid.NewGuid():N}".ToUpperInvariant();
    }
}