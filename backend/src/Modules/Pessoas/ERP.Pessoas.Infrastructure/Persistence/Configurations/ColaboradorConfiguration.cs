using System.Linq.Expressions;
using ERP.Pessoas.Domain;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Pessoas.Infrastructure.Persistence.Configurations;

/// <summary>Tabela do papel Colaborador (RN-20).</summary>
internal sealed class ColaboradorConfiguration : PapelConfiguration<Colaborador>
{
    protected override string Tabela => "Colaboradores";

    protected override Expression<Func<Pessoa, Colaborador?>> Navegacao => p => p.Colaborador;

    protected override void ConfigurePapel(EntityTypeBuilder<Colaborador> builder)
    {
        builder.Property(c => c.Cargo).HasMaxLength(150);
        builder.Property(c => c.Salario).HasPrecision(15, 2);
    }
}
