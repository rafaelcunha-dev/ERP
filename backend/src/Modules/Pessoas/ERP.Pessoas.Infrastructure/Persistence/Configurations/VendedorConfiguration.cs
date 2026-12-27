using System.Linq.Expressions;
using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Pessoas.Infrastructure.Persistence.Configurations;

/// <summary>Tabela do papel Vendedor (RN-18), com o código único entre os vendedores em atividade da empresa (D6).</summary>
internal sealed class VendedorConfiguration : PapelConfiguration<Vendedor>
{
    /// <summary>Cópia da marca de exclusão da pessoa, mantida pelo PessoasDbContext (D6); só existe para o índice do código.</summary>
    public const string PessoaExcluidaProperty = "PessoaExcluida";

    protected override string Tabela => "Vendedores";

    protected override Expression<Func<Pessoa, Vendedor?>> Navegacao => p => p.Vendedor;

    protected override void ConfigurePapel(EntityTypeBuilder<Vendedor> builder)
    {
        builder.Property(v => v.Codigo).HasMaxLength(30).UseCollation(PessoaConfiguration.CollationSemDiferencaDeCaixa);
        builder.Property(v => v.NomeExibicao).HasMaxLength(120);
        builder.Property(v => v.ComissaoPadrao).HasPrecision(5, 2);
        builder.Property(v => v.MetaMensal).HasPrecision(15, 2);
        builder.Property<bool>(PessoaExcluidaProperty);

        // Código único sem caixa (collation da coluna, D7 da atividade 4.7), sem papéis retirados nem pessoas excluídas (RN-18).
        builder.HasIndex(TenantDbContext.TenantIdProperty, nameof(Vendedor.Codigo))
            .IsUnique()
            .HasFilter("[Codigo] IS NOT NULL AND [Retirado] = 0 AND [PessoaExcluida] = 0");
    }
}
