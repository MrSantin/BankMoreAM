using BankMore.Account.Domain.Entities;
using BankMore.Account.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BankMore.Account.Infrastructure.Repositories.Configurations;

public sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usuario");

        builder.HasKey(x => x.IdUsuario);

        builder.Property(x => x.IdUsuario)
            .HasColumnName("idusuario")
            .ValueGeneratedNever()
            .IsRequired();

        builder.Property(x => x.Nome)
            .HasColumnName("nome")
            .HasMaxLength(150)
            .IsRequired();

        builder.Property(x => x.Cpf)
            .HasColumnName("cpf")
            .HasConversion(
                v => v.Valor,
                v => Cpf.Criar(v)!)
            .HasMaxLength(11)
            .IsUnicode(false)
            .IsRequired();

        builder.HasIndex(x => x.Cpf).IsUnique();

        builder.Property(x => x.Senha)
            .HasColumnName("senha")
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Salt)
            .HasColumnName("salt")
            .HasMaxLength(100)
            .IsRequired();
    }
}
