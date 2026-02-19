using BankMore.Account.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankMore.Account.Infrastructure.Repositories.Configurations;

public sealed class ContaCorrenteConfiguration : IEntityTypeConfiguration<ContaCorrente>
{
    public void Configure(EntityTypeBuilder<ContaCorrente> builder)
    {
        builder.ToTable("contacorrente");

        builder.HasKey(x => x.IdContaCorrente);

        builder.Property(x => x.IdContaCorrente)
            .HasColumnName("idcontacorrente")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.Numero)
            .HasColumnName("numero")
            .ValueGeneratedOnAdd()
            .IsRequired();

        builder.HasIndex(x => x.Numero).IsUnique();

        builder.Property(x => x.Nome)
            .HasColumnName("nome")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Ativo)
            .HasColumnName("ativo")
            .HasDefaultValue(true)
            .IsRequired();

        builder.Property(x => x.Senha)
            .HasColumnName("senha")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Salt)
            .HasColumnName("salt")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.IdUsuario)
            .HasColumnName("idusuario")
            .IsRequired();

        builder.HasIndex(x => x.IdUsuario).IsUnique();

        builder.HasOne(x => x.Usuario)
            .WithOne(x => x.ContaCorrente)
            .HasForeignKey<ContaCorrente>(x => x.IdUsuario)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
