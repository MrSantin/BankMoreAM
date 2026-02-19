using BankMore.Transfer.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankMore.Transfer.Infrastructure.Repositories.Configurations;

public sealed class TransferenciaConfiguration : IEntityTypeConfiguration<Transferencia>
{
    public void Configure(EntityTypeBuilder<Transferencia> builder)
    {
        builder.ToTable("transferencia");

        builder.HasKey(x => x.IdTransferencia);

        builder.Property(x => x.IdTransferencia)
            .HasColumnName("idtransferencia")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.IdContaOrigem)
            .HasColumnName("idcontacorrente_origem")
            .IsRequired();

        builder.Property(x => x.IdContaDestino)
            .HasColumnName("idcontacorrente_destino")
            .IsRequired();

        builder.Property(x => x.DataMovimento)
            .HasColumnName("datamovimento")
            .IsRequired();

        builder.Property(x => x.Valor)
            .HasColumnName("valor")
            .HasPrecision(18, 2)
            .IsRequired();

        builder.HasIndex(x => new { x.IdContaOrigem, x.DataMovimento });
        builder.HasIndex(x => new { x.IdContaDestino, x.DataMovimento });
    }
}
