using BankMore.Transfer.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BankMore.Transfer.Infrastructure.DbContexts;

public sealed class BankMoreTransferContext : DbContext
{
    public BankMoreTransferContext(DbContextOptions<BankMoreTransferContext> options) : base(options) { }

    public DbSet<Transferencia> Transferencias => Set<Transferencia>();
    public DbSet<Idempotencia> Idempotencias => Set<Idempotencia>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BankMoreTransferContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
