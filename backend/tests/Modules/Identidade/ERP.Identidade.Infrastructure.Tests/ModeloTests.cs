using ERP.Identidade.Infrastructure.Persistence;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>Identidade fora do isolamento (CA-E05-03): o contexto não herda do TenantDbContext, nenhuma entidade é da empresa, e as tabelas ficam no schema identidade.</summary>
public class ModeloTests(BancoDeTeste banco)
{
    // Nome da shadow property do TenantDbContext; a Identidade não referencia o ERP.BuildingBlocks.Infrastructure (D3).
    private const string TenantIdProperty = "TenantId";

    [Fact]
    public void O_contexto_herda_direto_do_DbContext_e_nao_do_TenantDbContext() =>
        Assert.Equal(typeof(DbContext), typeof(IdentidadeDbContext).BaseType);

    [Fact]
    public void Nenhuma_entidade_e_da_empresa_nem_tem_TenantId_ou_filtro_de_consulta()
    {
        foreach (IEntityType entidade in Entidades())
        {
            Assert.False(typeof(ITenantOwned).IsAssignableFrom(entidade.ClrType), $"{entidade.ClrType.Name} com a marca ITenantOwned.");
            Assert.Null(entidade.FindProperty(TenantIdProperty));
            Assert.Empty(entidade.GetDeclaredQueryFilters());
        }
    }

    [Fact]
    public void Toda_tabela_fica_no_schema_identidade()
    {
        foreach (IEntityType entidade in Entidades())
        {
            Assert.Equal(IdentidadeDbContext.Schema, entidade.GetSchema());
        }
    }

    // Modelo de design, como nos testes do Cadastro de Pessoas.
    private List<IEntityType> Entidades()
    {
        using var contexto = banco.CriarContexto();
        List<IEntityType> entidades = [.. contexto.GetService<IDesignTimeModel>().Model.GetEntityTypes()];
        Assert.Equal(3, entidades.Count); // Empresa, usuário e sessão: o teste não passa vazio.
        return entidades;
    }
}
