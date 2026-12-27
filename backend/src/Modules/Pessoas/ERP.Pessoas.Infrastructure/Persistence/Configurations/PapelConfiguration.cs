using System.Linq.Expressions;
using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Pessoas.Infrastructure.Persistence.Configurations;

/// <summary>Mapeamento comum dos papéis (D2 e D8 da Etapa 04): tabela própria, ligada à pessoa por FK composta, no máximo um por pessoa.</summary>
internal abstract class PapelConfiguration<TPapel> : IEntityTypeConfiguration<TPapel>
    where TPapel : Papel
{
    protected abstract string Tabela { get; }

    /// <summary>Navegação da pessoa para o papel, como Pessoa.Cliente.</summary>
    protected abstract Expression<Func<Pessoa, TPapel?>> Navegacao { get; }

    public void Configure(EntityTypeBuilder<TPapel> builder)
    {
        builder.ToTable(Tabela);

        builder.HasKey(p => p.Id).IsClustered(false);
        builder.Property(p => p.Id).ValueGeneratedNever(); // O Id é gerado no domínio (Entity).
        builder.Property<Guid>(TenantDbContext.TenantIdProperty);
        builder.Property<Guid>(PessoaConfiguration.PessoaIdProperty);

        // FK composta para a chave alternativa da pessoa; cascata na exclusão definitiva (D4).
        builder.HasOne<Pessoa>()
            .WithOne(Navegacao)
            .HasForeignKey<TPapel>(TenantDbContext.TenantIdProperty, PessoaConfiguration.PessoaIdProperty)
            .HasPrincipalKey<Pessoa>(TenantDbContext.TenantIdProperty, nameof(Pessoa.Id))
            .OnDelete(DeleteBehavior.Cascade);

        // 1:0..1 e tabela clusterizada pela pessoa dona (D2 e D8).
        builder.HasIndex(TenantDbContext.TenantIdProperty, PessoaConfiguration.PessoaIdProperty)
            .IsUnique()
            .IsClustered();

        ConfigurePapel(builder);
    }

    /// <summary>Colunas e regras próprias do papel.</summary>
    protected abstract void ConfigurePapel(EntityTypeBuilder<TPapel> builder);
}
