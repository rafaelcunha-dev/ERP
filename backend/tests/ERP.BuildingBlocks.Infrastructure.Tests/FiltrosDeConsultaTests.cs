using Microsoft.EntityFrameworkCore;

namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>Filtros de consulta (ADR 0003, seção 3.2; ADR 0004): CA-E04-03 e CA-E04-04.</summary>
public class FiltrosDeConsultaTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Contextos_sobre_o_mesmo_modelo_leem_a_propria_empresa_a_cada_consulta()
    {
        var (empresaA, empresaB) = BancoDeTeste.NovasEmpresas();
        var registroA = await banco.GravarAsync(empresaA, new RegistroDeTeste());
        var registroB = await banco.GravarAsync(empresaB, new RegistroDeTeste());

        await using var contextoA = banco.CriarContexto(empresaA);
        await using var contextoB = banco.CriarContexto(empresaB);
        Assert.Same(contextoA.Model, contextoB.Model);

        Assert.Equal([registroA.Id], await IdsAsync(contextoA.Registros));
        Assert.Equal([registroB.Id], await IdsAsync(contextoB.Registros));
        Assert.Equal([registroA.Id], await IdsAsync(contextoA.Registros)); // De novo na A, depois da B.
    }

    [Fact]
    public async Task Desligar_so_o_filtro_de_exclusao_mostra_so_as_excluidas_da_propria_empresa()
    {
        var (empresaA, empresaB) = BancoDeTeste.NovasEmpresas();
        var excluidoA = await banco.GravarAsync(empresaA, new RegistroDeTeste { Excluida = true });
        await banco.GravarAsync(empresaB, new RegistroDeTeste { Excluida = true });

        await using var contexto = banco.CriarContexto(empresaA);

        Assert.Empty(await IdsAsync(contexto.Registros)); // Com os dois filtros, a excluída não aparece.
        Assert.Equal([excluidoA.Id], await IdsAsync(contexto.Registros.IgnoreQueryFilters([TenantDbContext.SoftDeleteFilter])));
    }

    private static Task<List<Guid>> IdsAsync(IQueryable<RegistroDeTeste> consulta) =>
        consulta.Select(r => r.Id).ToListAsync(Cancelamento);
}
