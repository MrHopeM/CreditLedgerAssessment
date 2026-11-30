using CreditLedger.Core.Domain;
using Microsoft.EntityFrameworkCore;

namespace CreditLedger.Infrastructure.Persistence;

public class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options)
{
    public DbSet<Adjustment> Adjustments => Set<Adjustment>();


    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LedgerDbContext).Assembly);
    }
}