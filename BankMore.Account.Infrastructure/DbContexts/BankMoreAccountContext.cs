using BankMore.Account.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BankMore.Account.Infrastructure.DbContexts;

public sealed class BankMoreAccountContext : DbContext
{
    public BankMoreAccountContext(DbContextOptions<BankMoreAccountContext> options) : base(options) { }

    public DbSet<ContaCorrente> ContasCorrente => Set<ContaCorrente>();
    public DbSet<Movimento> Movimentos => Set<Movimento>();
    public DbSet<Idempotencia> Idempotencias => Set<Idempotencia>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BankMoreAccountContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
