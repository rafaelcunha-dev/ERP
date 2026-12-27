using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Pessoas.Infrastructure.Persistence.Configurations;

/// <summary>Tabela dos endereços (RN-21 e RN-22): ligada à pessoa por FK composta e clusterizada pela pessoa dona (D2, D4 e D8 da Etapa 04).</summary>
internal sealed class EnderecoConfiguration : IEntityTypeConfiguration<Endereco>
{
    public void Configure(EntityTypeBuilder<Endereco> builder)
    {
        builder.ToTable("Enderecos");

        builder.HasKey(e => e.Id).IsClustered(false);
        builder.Property(e => e.Id).ValueGeneratedNever(); // O Id é gerado no domínio (Entity).
        builder.Property<Guid>(TenantDbContext.TenantIdProperty);
        builder.Property<Guid>(PessoaConfiguration.PessoaIdProperty);

        // FK composta para a chave alternativa da pessoa; cascata na exclusão definitiva (D4).
        // O endereço retirado da lista pela pessoa é apagado no SaveChanges (relação obrigatória).
        builder.HasOne<Pessoa>()
            .WithMany(p => p.Enderecos)
            .HasForeignKey(TenantDbContext.TenantIdProperty, PessoaConfiguration.PessoaIdProperty)
            .HasPrincipalKey(TenantDbContext.TenantIdProperty, nameof(Pessoa.Id))
            .OnDelete(DeleteBehavior.Cascade);

        // D8: tabela clusterizada pela pessoa dona; único porque contém o Id.
        builder.HasIndex(TenantDbContext.TenantIdProperty, PessoaConfiguration.PessoaIdProperty, nameof(Endereco.Id))
            .IsUnique()
            .IsClustered();

        builder.Property(e => e.NomeLocal).HasMaxLength(60);
        builder.Property(e => e.Cep).HasMaxLength(8);
        builder.Property(e => e.Logradouro).HasMaxLength(150);
        builder.Property(e => e.Numero).HasMaxLength(20);
        builder.Property(e => e.Complemento).HasMaxLength(150);
        builder.Property(e => e.Bairro).HasMaxLength(100);
        builder.Property(e => e.Cidade).HasMaxLength(100);
        builder.Property(e => e.Uf).HasMaxLength(2);
        builder.Property(e => e.CodigoIbge).HasMaxLength(7);
    }
}
