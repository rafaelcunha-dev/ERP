using ERP.BuildingBlocks.Application;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>D5 da atividade 4.7: os filtros só valem na raiz da hierarquia, e um marcador abaixo dela recusa o modelo.</summary>
public class HierarquiaDeTiposTests
{
    [Fact]
    public void Tipo_derivado_com_marcador_que_a_raiz_nao_tem_recusa_o_modelo()
    {
        // Montar o modelo não abre conexão: a connection string só satisfaz o provider.
        using var contexto = new ContextoComHierarquia(
            new DbContextOptionsBuilder<ContextoComHierarquia>().UseSqlServer(@"Server=(localdb)\MSSQLLocalDB").Options);

        var erro = Assert.Throws<InvalidOperationException>(() => contexto.Model);
        Assert.Contains(nameof(DerivadoComMarcador), erro.Message);
    }

    private sealed class ContextoComHierarquia(DbContextOptions<ContextoComHierarquia> options)
        : TenantDbContext(options, new SemEmpresa())
    {
        protected override void ConfigureModel(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<BaseSemMarcador>().HasKey(b => b.Id);
            modelBuilder.Entity<DerivadoComMarcador>();
        }
    }

    private class BaseSemMarcador
    {
        public Guid Id { get; set; }
    }

    private sealed class DerivadoComMarcador : BaseSemMarcador, ITenantOwned
    {
    }

    private sealed class SemEmpresa : ITenantContext
    {
        public Guid? TenantId => null;
    }
}
