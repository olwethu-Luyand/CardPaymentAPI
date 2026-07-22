using Microsoft.EntityFrameworkCore;
using PaymentSystem.Data;
using PaymentSystem.Models;
using TshwaneBusTicketingSystem;

namespace PaymentSystem.Services;

public class CardTopUpService
{
    private readonly PaymentDbContext _context;

    public CardTopUpService(PaymentDbContext context)
    {
        _context = context;
    }

    public async Task<TopUpResponse> TopUpCardAsync(
        TopUpRequest request
    )
    {
        if (string.IsNullOrWhiteSpace(request.JwtToken) ||
            string.IsNullOrWhiteSpace(request.UserId) ||
            !IsValidJwt(request.JwtToken))
        {
            return new TopUpResponse
            {
                Success = false,
                Message = "A valid JWT token and user ID are required."
            };
        }

        if (request.BusCardId <= 0)
        {
            return new TopUpResponse
            {
                Success = false,
                Message = "A valid bus card ID is required."
            };
        }

        if (request.Amount <= 0)
        {
            return new TopUpResponse
            {
                Success = false,
                Message = "Amount must be greater than zero."
            };
        }

        var paymentCard = new VirtualCard(
            request.CardNumber ?? string.Empty,
            request.CardHolderName ?? string.Empty,
            request.ExpiryDate ?? string.Empty,
            request.CVV ?? string.Empty
        );

        if (!paymentCard.Validate())
        {
            return new TopUpResponse
            {
                Success = false,
                Message = "Payment card details are invalid."
            };
        }

        var busCard = await _context.BusCards
            .FirstOrDefaultAsync(card =>
                card.BusCardId == request.BusCardId);

        if (busCard == null)
        {
            return new TopUpResponse
            {
                Success = false,
                Message = "Bus card was not found."
            };
        }

        if (!string.Equals(
                busCard.UserId,
                request.UserId,
                StringComparison.OrdinalIgnoreCase))
        {
            return new TopUpResponse
            {
                Success = false,
                Message = "The bus card does not belong to this user."
            };
        }

        if (!string.Equals(
                busCard.Status,
                "Active",
                StringComparison.OrdinalIgnoreCase))
        {
            return new TopUpResponse
            {
                Success = false,
                Message = "Only active bus cards can be topped up."
            };
        }

        decimal topUpRemaining = request.Amount;
        decimal advanceDeducted = 0;
        decimal serviceFeeDeducted = 0;

        await using var databaseTransaction =
            await _context.Database.BeginTransactionAsync();

        try
        {
            var activeAdvance = await _context.TravelAdvances
                .Where(advance =>
                    advance.BusCardId == busCard.BusCardId &&
                    advance.Status != "Repaid")
                .OrderBy(advance => advance.RequestedAt)
                .FirstOrDefaultAsync();

            if (activeAdvance != null)
            {
                decimal advanceOutstanding =
                    Math.Min(
                        activeAdvance.AdvanceAmount,
                        activeAdvance.OutstandingAmount
                    );

                advanceDeducted = Math.Min(
                    topUpRemaining,
                    advanceOutstanding
                );

                activeAdvance.OutstandingAmount -= advanceDeducted;
                topUpRemaining -= advanceDeducted;

                decimal unpaidServiceFee =
                    Math.Min(
                        activeAdvance.ServiceFee,
                        activeAdvance.OutstandingAmount
                    );

                serviceFeeDeducted = Math.Min(
                    topUpRemaining,
                    unpaidServiceFee
                );

                activeAdvance.OutstandingAmount -= serviceFeeDeducted;
                topUpRemaining -= serviceFeeDeducted;

                if (activeAdvance.OutstandingAmount <= 0)
                {
                    activeAdvance.OutstandingAmount = 0;
                    activeAdvance.Status = "Repaid";
                    activeAdvance.RepaidAt = DateTime.UtcNow;
                }
                else
                {
                    activeAdvance.Status = "PartiallyRepaid";
                }
            }

            busCard.Balance += topUpRemaining;

            string reference =
                $"TOP-{Guid.NewGuid():N}".ToUpperInvariant();

            var topUpTransaction = new CardTransaction
            {
                BusCardId = busCard.BusCardId,
                Amount = request.Amount,
                TransactionType = "TopUp",
                Status = "Successful",
                Reference = reference,
                BalanceAfter = busCard.Balance,
                Description = "Bus card top-up completed.",
                TransactionDate = DateTime.UtcNow
            };

            _context.CardTransactions.Add(topUpTransaction);

            if (advanceDeducted > 0)
            {
                _context.CardTransactions.Add(
                    new CardTransaction
                    {
                        BusCardId = busCard.BusCardId,
                        TravelAdvanceId = activeAdvance?.TravelAdvanceId,
                        Amount = advanceDeducted,
                        TransactionType = "AdvanceRepayment",
                        Status = "Successful",
                        Reference =
                            $"REP-{Guid.NewGuid():N}"
                                .ToUpperInvariant(),
                        BalanceAfter = busCard.Balance,
                        Description =
                            "Travel advance deducted from top-up.",
                        TransactionDate = DateTime.UtcNow
                    }
                );
            }

            if (serviceFeeDeducted > 0)
            {
                _context.CardTransactions.Add(
                    new CardTransaction
                    {
                        BusCardId = busCard.BusCardId,
                        TravelAdvanceId = activeAdvance?.TravelAdvanceId,
                        Amount = serviceFeeDeducted,
                        TransactionType = "AdvanceServiceFee",
                        Status = "Successful",
                        Reference =
                            $"FEE-{Guid.NewGuid():N}"
                                .ToUpperInvariant(),
                        BalanceAfter = busCard.Balance,
                        Description =
                            "R5 travel advance service fee deducted.",
                        TransactionDate = DateTime.UtcNow
                    }
                );
            }

            await _context.SaveChangesAsync();
            await databaseTransaction.CommitAsync();

            decimal totalDebtDeducted =
                advanceDeducted + serviceFeeDeducted;

            return new TopUpResponse
            {
                Success = true,
                Message = totalDebtDeducted > 0
                    ? "Top-up completed and travel advance repayment deducted."
                    : "Top-up completed successfully.",
                Reference = reference,
                TopUpAmount = request.Amount,
                AdvanceDeducted = advanceDeducted,
                ServiceFeeDeducted = serviceFeeDeducted,
                TotalDebtDeducted = totalDebtDeducted,
                AmountAddedToBalance = topUpRemaining,
                NewBalance = busCard.Balance,
                UserId = request.UserId
            };
        }
        catch
        {
            await databaseTransaction.RollbackAsync();
            throw;
        }
    }

    private static bool IsValidJwt(string token)
    {
        var parts = token.Split('.');

        return parts.Length == 3 &&
               !string.IsNullOrWhiteSpace(parts[0]) &&
               !string.IsNullOrWhiteSpace(parts[1]) &&
               !string.IsNullOrWhiteSpace(parts[2]);
    }
}