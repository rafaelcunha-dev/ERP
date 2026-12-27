using Microsoft.EntityFrameworkCore;

namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>
/// Fundação dos testes de integração: o banco é criado a partir do modelo, e o TenantDbContext marca a entidade mínima.
/// Os comportamentos da seção 3.6 do ADR 0003, o TESTE-07, o TESTE-09 e os filtros de consulta ficam em
/// ValidacoesDoEfCoreTests, ProtecaoNaGravacaoTests, OperacaoSemEmpresaTests e FiltrosDeConsultaTests.
/// </summary>
public class TenantDbContextTests(BancoDeTeste banco)
{
    [Fact]
    public async Task Banco_de_teste_existe_durante_a_execucao()
    {
        await using var contexto = banco.CriarContexto(Guid.CreateVersion7());

        Assert.True(await contexto.Database.CanConnectAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Entidade_marcada_recebe_o_TenantId_obrigatorio_e_os_dois_filtros_nomeados()
    {
        using var contexto = banco.CriarContexto(Guid.CreateVersion7());
        var entidade = contexto.Model.FindEntityType(typeof(RegistroDeTeste))!;

        var tenantId = entidade.FindProperty(TenantDbContext.TenantIdProperty);
        Assert.NotNull(tenantId);
        Assert.True(tenantId.IsShadowProperty());
        Assert.False(tenantId.IsNullable);
        Assert.Equal(
            [TenantDbContext.SoftDeleteFilter, TenantDbContext.TenantFilter],
            entidade.GetDeclaredQueryFilters().Select(filtro => filtro.Key).Order());
    }

    [Fact]
    public void Tipo_mapeado_como_coluna_nao_vira_entidade()
    {
        using var contexto = banco.CriarContexto(Guid.CreateVersion7());

        Assert.Null(contexto.Model.FindEntityType(typeof(CodigoDeTeste)));
        Assert.NotNull(contexto.Model.FindEntityType(typeof(RegistroDeTeste))!.FindProperty(nameof(RegistroDeTeste.Codigo)));
    }
}
