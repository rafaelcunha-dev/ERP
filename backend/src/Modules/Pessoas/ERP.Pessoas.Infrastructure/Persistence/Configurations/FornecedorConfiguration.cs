using System.Linq.Expressions;
using ERP.Pessoas.Domain;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Pessoas.Infrastructure.Persistence.Configurations;

/// <summary>Tabela do papel Fornecedor (RN-17).</summary>
internal sealed class FornecedorConfiguration : PapelConfiguration<Fornecedor>
{
    protected override string Tabela => "Fornecedores";

    protected override Expression<Func<Pessoa, Fornecedor?>> Navegacao => p => p.Fornecedor;

    protected override void ConfigurePapel(EntityTypeBuilder<Fornecedor> builder)
    {
        builder.Property(f => f.PedidoMinimo).HasPrecision(15, 2);
        builder.Property(f => f.ChavePix).HasMaxLength(150);
    }
}
