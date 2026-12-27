using System.Linq.Expressions;
using ERP.BuildingBlocks.Infrastructure;
using ERP.Pessoas.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Pessoas.Infrastructure.Persistence.Configurations;

/// <summary>Tabela do papel Cliente (RN-16).</summary>
internal sealed class ClienteConfiguration : PapelConfiguration<Cliente>
{
    protected override string Tabela => "Clientes";

    protected override Expression<Func<Pessoa, Cliente?>> Navegacao => p => p.Cliente;

    protected override void ConfigurePapel(EntityTypeBuilder<Cliente> builder)
    {
        builder.Property(c => c.LimiteCredito).HasPrecision(15, 2);
        builder.Property(c => c.DescontoFixo).HasPrecision(5, 2);

        // Sem FK: as condições de pagamento são do módulo de Vendas (RN-16; ADR 0002, seção 5).
        // CondicaoPagamentoId fica como coluna comum.

        // Vendedor responsável: outra pessoa (ou a própria) da mesma empresa; sem cascata, e a referência é limpa
        // pela própria operação antes da exclusão definitiva do vendedor (D4; CA-E04-10). ClientNoAction: o EF Core
        // não limpa a referência de um cliente rastreado, e quem recusa é o banco (o NoAction a limpava em silêncio).
        builder.HasOne<Pessoa>()
            .WithMany()
            .HasForeignKey(TenantDbContext.TenantIdProperty, nameof(Cliente.VendedorResponsavelId))
            .HasPrincipalKey(TenantDbContext.TenantIdProperty, nameof(Pessoa.Id))
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
