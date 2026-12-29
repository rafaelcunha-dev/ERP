using ERP.Identidade.Domain;
using ERP.Identidade.Infrastructure.Persistence;
using ERP.Identidade.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>Sessão no banco (D6 e D7 da atividade 5.5): hashes trocados na coluna JSON, busca do SessaoRepository só nas sessões em vigor e versão de linha contra duas renovações simultâneas.</summary>
public class SessoesTests(BancoDeTeste banco)
{
    private static readonly DateTimeOffset _login = new(2026, 12, 28, 8, 0, 0, TimeSpan.FromHours(-3));

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Os_hashes_trocados_sobrevivem_a_gravacao_e_o_reuso_depois_da_releitura_encerra_a_sessao()
    {
        string r1 = NovoHash(), r2 = NovoHash(), r3 = NovoHash();
        Sessao sessao = await AbrirSessaoAsync(r1, _login);
        await RenovarAsync(sessao.Id, r1, r2, _login.AddMinutes(15));
        await RenovarAsync(sessao.Id, r2, r3, _login.AddMinutes(30));

        await using (var contexto = banco.CriarContexto())
        {
            Sessao lida = await contexto.Sessoes.SingleAsync(s => s.Id == sessao.Id, Cancelamento);
            Assert.Equal(r3, lida.HashDoTokenVigente);
            Assert.Equal(_login, lida.AbertaEm);

            Result reuso = lida.Renovar(r1, NovoHash(), _login.AddMinutes(45));

            Assert.True(reuso.IsFailure);
            await contexto.SaveChangesAsync(Cancelamento);
        }

        await using var releitura = banco.CriarContexto();
        Assert.True((await releitura.Sessoes.SingleAsync(s => s.Id == sessao.Id, Cancelamento)).Encerrada);
    }

    [Fact]
    public async Task A_busca_acha_a_sessao_em_vigor_pelo_hash_vigente_e_pelo_hash_trocado()
    {
        string r1 = NovoHash(), r2 = NovoHash();
        Sessao sessao = await AbrirSessaoAsync(r1, _login);
        await RenovarAsync(sessao.Id, r1, r2, _login.AddMinutes(15));
        DateTimeOffset agora = _login.AddHours(1);

        await using var contexto = banco.CriarContexto();

        Assert.Equal(sessao.Id, (await EmVigorPeloHashAsync(contexto, r2, agora))?.Id);
        Assert.Equal(sessao.Id, (await EmVigorPeloHashAsync(contexto, r1, agora))?.Id);
    }

    [Fact]
    public async Task A_busca_ignora_a_sessao_encerrada_e_a_vencida()
    {
        string encerrada = NovoHash(), vencida = NovoHash();
        Sessao sessao = await AbrirSessaoAsync(encerrada, _login);
        await AbrirSessaoAsync(vencida, _login.AddHours(-12));
        await using (var contexto = banco.CriarContexto())
        {
            (await contexto.Sessoes.SingleAsync(s => s.Id == sessao.Id, Cancelamento)).Encerrar();
            await contexto.SaveChangesAsync(Cancelamento);
        }

        await using var consulta = banco.CriarContexto();

        Assert.Null(await EmVigorPeloHashAsync(consulta, encerrada, _login));
        Assert.Null(await EmVigorPeloHashAsync(consulta, vencida, _login));
    }

    // RN-ID-11: a sessão das 8h00 vale até antes das 20h00 (CA-ID-65 e CA-ID-66 no banco).
    [Fact]
    public async Task A_busca_acha_a_sessao_ate_um_minuto_antes_das_12_horas_e_nao_nas_12_horas()
    {
        string hash = NovoHash();
        Sessao sessao = await AbrirSessaoAsync(hash, _login);

        await using var contexto = banco.CriarContexto();

        Assert.Equal(sessao.Id, (await EmVigorPeloHashAsync(contexto, hash, _login.AddHours(12).AddMinutes(-1)))?.Id);
        Assert.Null(await EmVigorPeloHashAsync(contexto, hash, _login.AddHours(12)));
    }

    [Fact]
    public async Task Na_renovacao_simultanea_da_mesma_sessao_so_a_primeira_grava()
    {
        string r1 = NovoHash();
        Sessao sessao = await AbrirSessaoAsync(r1, _login);
        await using var primeiro = banco.CriarContexto();
        await using var segundo = banco.CriarContexto();
        Sessao lidaPeloPrimeiro = await primeiro.Sessoes.SingleAsync(s => s.Id == sessao.Id, Cancelamento);
        Sessao lidaPeloSegundo = await segundo.Sessoes.SingleAsync(s => s.Id == sessao.Id, Cancelamento);

        Assert.True(lidaPeloPrimeiro.Renovar(r1, NovoHash(), _login.AddMinutes(15)).IsSuccess);
        Assert.True(lidaPeloSegundo.Renovar(r1, NovoHash(), _login.AddMinutes(15)).IsSuccess);
        await primeiro.SaveChangesAsync(Cancelamento);

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => segundo.SaveChangesAsync(Cancelamento));
    }

    // A consulta da 5.5 (D6) está no SessaoRepository desde a atividade 5.6.
    private static Task<Sessao?> EmVigorPeloHashAsync(IdentidadeDbContext contexto, string hash, DateTimeOffset agora) =>
        new SessaoRepository(contexto).ObterEmVigorPeloHashAsync(hash, agora, Cancelamento);

    private static string NovoHash() => Guid.CreateVersion7().ToString("N");

    private async Task<Sessao> AbrirSessaoAsync(string hash, DateTimeOffset abertaEm)
    {
        Empresa empresa = Empresa.Cadastrar(BancoDeTeste.NovoCnpj(), "Empresa de Teste").Value;
        Usuario usuario = Usuario.Cadastrar(empresa, "Usuário de Teste", BancoDeTeste.NovoEmail(), "hash-da-senha").Value;
        Sessao sessao = Sessao.Abrir(usuario, hash, abertaEm);

        await using var contexto = banco.CriarContexto();
        contexto.AddRange(empresa, usuario, sessao);
        await contexto.SaveChangesAsync(Cancelamento);
        return sessao;
    }

    private async Task RenovarAsync(Guid sessaoId, string apresentado, string novo, DateTimeOffset agora)
    {
        await using var contexto = banco.CriarContexto();
        Sessao sessao = await contexto.Sessoes.SingleAsync(s => s.Id == sessaoId, Cancelamento);
        Assert.True(sessao.Renovar(apresentado, novo, agora).IsSuccess);
        await contexto.SaveChangesAsync(Cancelamento);
    }
}
