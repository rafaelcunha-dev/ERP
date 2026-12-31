using ERP.BuildingBlocks.Infrastructure;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ERP.Pessoas.Infrastructure.Tests;

/// <summary>Regras do modelo do PessoasDbContext (CA-E04-05): isolamento por empresa em toda entidade, FK, índice e chave.</summary>
public class RegrasDoModeloTests(BancoDeTeste banco)
{
    [Fact]
    public void Toda_entidade_e_da_empresa_com_TenantId_obrigatorio_e_filtro_de_empresa()
    {
        foreach (IEntityType entidade in Entidades())
        {
            Assert.True(typeof(ITenantOwned).IsAssignableFrom(entidade.ClrType), $"{entidade.ClrType.Name} sem a marca ITenantOwned.");

            IProperty? tenantId = entidade.FindProperty(TenantDbContext.TenantIdProperty);
            Assert.NotNull(tenantId);
            Assert.False(tenantId.IsNullable, $"{entidade.ClrType.Name} com o TenantId opcional.");
            Assert.Contains(TenantDbContext.TenantFilter, entidade.GetDeclaredQueryFilters().Select(filtro => filtro.Key));
        }
    }

    [Fact]
    public void Toda_FK_comeca_por_TenantId_nos_dois_lados()
    {
        foreach (IForeignKey fk in Entidades().SelectMany(entidade => entidade.GetForeignKeys()))
        {
            Assert.True(ComecaPorTenantId(fk.Properties), $"FK {fk.GetConstraintName()} não começa por TenantId.");
            Assert.True(ComecaPorTenantId(fk.PrincipalKey.Properties), $"FK {fk.GetConstraintName()} aponta para uma chave sem TenantId.");
        }
    }

    [Fact]
    public void Todo_indice_e_toda_chave_alternativa_comecam_por_TenantId()
    {
        foreach (IEntityType entidade in Entidades())
        {
            foreach (IIndex indice in entidade.GetIndexes())
            {
                Assert.True(ComecaPorTenantId(indice.Properties), $"Índice {indice.GetDatabaseName()} não começa por TenantId.");
            }

            foreach (IKey chave in entidade.GetKeys().Where(chave => !chave.IsPrimaryKey()))
            {
                Assert.True(ComecaPorTenantId(chave.Properties), $"Chave {chave.GetName()} não começa por TenantId.");
            }

            // Exceção da regra: a PK é só o Id, não clusterizada (D8 da Etapa 04); a ordem física vem do índice
            // clusterizado, que começa por TenantId e é verificado acima.
            IKey primaria = entidade.FindPrimaryKey()!;
            Assert.Equal([nameof(Entity.Id)], primaria.Properties.Select(propriedade => propriedade.Name));
            Assert.False(primaria.IsClustered());
        }
    }

    [Fact]
    public void O_modelo_monta_sem_avisos_do_EF_Core()
    {
        // Com todo aviso como exceção (BancoDeTeste), montar o modelo comprova, entre outros, a ausência do aviso
        // sobre filtro na ponta obrigatória da relação (ponto herdado da atividade 4.3).
        using var contexto = banco.CriarContexto(BancoDeTeste.NovaEmpresa());

        Assert.NotEmpty(contexto.Model.GetEntityTypes());
    }

    // Modelo de design: o de execução, otimizado para leitura, não guarda anotações como a de índice clusterizado.
    private List<IEntityType> Entidades()
    {
        using var contexto = banco.CriarContexto(BancoDeTeste.NovaEmpresa());
        List<IEntityType> entidades = [.. contexto.GetService<IDesignTimeModel>().Model.GetEntityTypes()];
        Assert.Equal(9, entidades.Count); // Pessoa, cinco papéis, endereço, contato e foto: o teste não passa vazio.
        return entidades;
    }

    private static bool ComecaPorTenantId(IReadOnlyList<IProperty> propriedades) =>
        propriedades[0].Name == TenantDbContext.TenantIdProperty;
}
