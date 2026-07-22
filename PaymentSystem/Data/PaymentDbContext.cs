using Microsoft.EntityFrameworkCore;
using PaymentSystem.Models;

namespace PaymentSystem.Data;

public class PaymentDbContext : DbContext
{
    public PaymentDbContext(
        DbContextOptions<PaymentDbContext> options
    ) : base(options)
    {
    }

    public DbSet<BusCard> BusCards { get; set; }

    public DbSet<TravelAdvance> TravelAdvances { get; set; }

    public DbSet<CardTransaction> CardTransactions { get; set; }
}