using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>
/// TESTE-07 — Proteção na gravação (ADR 0003, seções 3.3 e 4). Os dois primeiros testes também comprovam o item 3 da seção 3.6.
/// Na entidade raiz, o TenantId faz parte da chave alternativa, e o EF Core recusa a troca antes do interceptor;
/// na filha, ele faz parte só da FK, e quem recusa é o interceptor.
/// </summary>
public class ProtecaoNaGravacaoTests(BancoDeTeste banco)
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Inclusao_grava_o_TenantId_da_empresa_do_contexto()
    {
        var empresa = Guid.CreateVersion7();
        var registro = await banco.GravarAsync(empresa, new RegistroDeTeste());

        Assert.Equal(empresa, await LerTenantIdAsync<RegistroDeTeste>(empresa, registro.Id));
    }

    [Fact]
    public async Task Inclusao_substitui_o_TenantId_definido_antes_da_gravacao()
    {
        var (empresaA, empresaB) = BancoDeTeste.NovasEmpresas();
        var registro = new RegistroDeTeste();

        await using (var contexto = banco.CriarContexto(empresaA))
        {
            contexto.Entry(registro).Property<Guid>(TenantDbContext.TenantIdProperty).CurrentValue = empresaB;
            contexto.Registros.Add(registro);
            await contexto.SaveChangesAsync(Cancelamento);
        }

        Assert.Equal(empresaA, await LerTenantIdAsync<RegistroDeTeste>(empresaA, registro.Id));
    }

    [Fact]
    public async Task Troca_do_TenantId_da_entidade_raiz_e_recusada_pelo_EF_Core_antes_da_gravacao()
    {
        var (empresaA, empresaB) = BancoDeTeste.NovasEmpresas();
        var registro = await banco.GravarAsync(empresaA, new RegistroDeTeste());

        await using (var contexto = banco.CriarContexto(empresaA))
        {
            var rastreado = await contexto.Registros.SingleAsync(r => r.Id == registro.Id, Cancelamento);
            var tenantId = contexto.Entry(rastreado).Property<Guid>(TenantDbContext.TenantIdProperty);

            var erro = Assert.Throws<InvalidOperationException>(() => tenantId.CurrentValue = empresaB);
            Assert.Contains("is part of a key", erro.Message, StringComparison.Ordinal);
        }

        Assert.Equal(empresaA, await LerTenantIdAsync<RegistroDeTeste>(empresaA, registro.Id));
    }

    [Fact]
    public async Task Troca_do_TenantId_da_entidade_filha_e_recusada_pelo_interceptor_e_nada_e_gravado()
    {
        var (empresaA, empresaB) = BancoDeTeste.NovasEmpresas();
        var registro = await banco.GravarAsync(empresaA, new RegistroDeTeste());
        var filho = await banco.GravarAsync(empresaA, new RegistroFilhoDeTeste { RegistroId = registro.Id });
        var outro = new RegistroDeTeste();

        await using (var contexto = banco.CriarContexto(empresaA))
        {
            var rastreado = await contexto.Filhos.SingleAsync(f => f.Id == filho.Id, Cancelamento);
            contexto.Entry(rastreado).Property<Guid>(TenantDbContext.TenantIdProperty).CurrentValue = empresaB;
            contexto.Registros.Add(outro); // Outra alteração pendente na mesma gravação.

            var erro = await Assert.ThrowsAsync<InvalidOperationException>(() => contexto.SaveChangesAsync(Cancelamento));
            Assert.Equal("Tentativa de mudar a empresa de um registro.", erro.Message);
        }

        Assert.Equal(empresaA, await LerTenantIdAsync<RegistroFilhoDeTeste>(empresaA, filho.Id));
        Assert.False(await ExisteAsync<RegistroDeTeste>(empresaA, outro.Id));
    }

    [Theory]
    [InlineData(EntityState.Modified)]
    [InlineData(EntityState.Deleted)]
    public async Task Registro_de_outra_empresa_rastreado_e_recusado_pelo_interceptor_e_nada_e_gravado(EntityState estado)
    {
        var (empresaA, empresaB) = BancoDeTeste.NovasEmpresas();
        var registro = await banco.GravarAsync(empresaA, new RegistroDeTeste { Nome = "antes" });
        var outro = new RegistroDeTeste();

        await using (var contexto = banco.CriarContexto(empresaB))
        {
            // O objeto gravado pela empresa A, anexado ao contexto da B com a empresa original.
            var entrada = contexto.Entry(registro);
            entrada.Property<Guid>(TenantDbContext.TenantIdProperty).CurrentValue = empresaA;
            registro.Nome = "depois";
            entrada.State = estado;
            contexto.Registros.Add(outro); // Outra alteração pendente na mesma gravação.

            var erro = await Assert.ThrowsAsync<InvalidOperationException>(() => contexto.SaveChangesAsync(Cancelamento));
            Assert.Equal("Alteração ou exclusão de um registro de outra empresa.", erro.Message);
        }

        Assert.Equal("antes", await LerNomeAsync(empresaA, registro.Id));
        Assert.False(await ExisteAsync<RegistroDeTeste>(empresaB, outro.Id));
    }

    private async Task<Guid> LerTenantIdAsync<T>(Guid empresa, Guid id)
        where T : Entity
    {
        await using var contexto = banco.CriarContexto(empresa);
        return await contexto.Set<T>()
            .Where(e => e.Id == id)
            .Select(e => EF.Property<Guid>(e, TenantDbContext.TenantIdProperty))
            .SingleAsync(Cancelamento);
    }

    private async Task<bool> ExisteAsync<T>(Guid empresa, Guid id)
        where T : Entity
    {
        await using var contexto = banco.CriarContexto(empresa);
        return await contexto.Set<T>().AnyAsync(e => e.Id == id, Cancelamento);
    }

    private async Task<string?> LerNomeAsync(Guid empresa, Guid id)
    {
        await using var contexto = banco.CriarContexto(empresa);
        return await contexto.Registros.Where(r => r.Id == id).Select(r => r.Nome).SingleOrDefaultAsync(Cancelamento);
    }
}
