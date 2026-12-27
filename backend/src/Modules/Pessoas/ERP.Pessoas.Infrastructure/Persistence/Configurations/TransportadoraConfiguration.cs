using System.Linq.Expressions;
using ERP.Pessoas.Domain;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Pessoas.Infrastructure.Persistence.Configurations;

/// <summary>Tabela do papel Transportadora (RN-19).</summary>
internal sealed class TransportadoraConfiguration : PapelConfiguration<Transportadora>
{
    protected override string Tabela => "Transportadoras";

    protected override Expression<Func<Pessoa, Transportadora?>> Navegacao => p => p.Transportadora;

    protected override void ConfigurePapel(EntityTypeBuilder<Transportadora> builder)
    {
        builder.Property(t => t.ContatoResponsavel).HasMaxLength(100);
        builder.Property(t => t.SiteRastreio).HasMaxLength(150);
    }
}
