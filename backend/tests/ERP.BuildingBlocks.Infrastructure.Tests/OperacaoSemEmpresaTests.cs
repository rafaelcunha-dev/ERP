using System.Data;
using Microsoft.EntityFrameworkCore;

namespace ERP.BuildingBlocks.Infrastructure.Tests;

/// <summary>
/// TESTE-09 — Operação sem empresa no contexto (ADR 0003, seções 3.2, 3.3 e 4).
/// Nenhuma conexão aberta comprova que a operação não chegou ao banco: nada foi consultado nem gravado.
/// </summary>
public class OperacaoSemEmpresaTests(BancoDeTeste banco)
{
    private const string SemEmpresa = "Operação sem empresa no contexto.";

    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public Task Consulta_sem_empresa_lanca_excecao_sem_consultar_o_banco() =>
        AfirmarRecusaSemAcessoAoBancoAsync(contexto => contexto.Registros.ToListAsync(Cancelamento));

    [Fact]
    public Task ExecuteUpdate_sem_empresa_lanca_excecao_sem_consultar_o_banco() =>
        AfirmarRecusaSemAcessoAoBancoAsync(contexto =>
            contexto.Registros.ExecuteUpdateAsync(s => s.SetProperty(r => r.Nome, "depois"), Cancelamento));

    [Fact]
    public Task ExecuteDelete_sem_empresa_lanca_excecao_sem_consultar_o_banco() =>
        AfirmarRecusaSemAcessoAoBancoAsync(contexto => contexto.Registros.ExecuteDeleteAsync(Cancelamento));

    [Fact]
    public Task Gravacao_sem_empresa_lanca_excecao_no_interceptor_e_nada_e_gravado() =>
        AfirmarRecusaSemAcessoAoBancoAsync(contexto =>
        {
            contexto.Registros.Add(new RegistroDeTeste());
            return contexto.SaveChangesAsync(Cancelamento);
        });

    /// <summary>Executa a operação num contexto sem empresa e afirma a exceção de empresa ausente, sem nenhuma conexão aberta.</summary>
    private async Task AfirmarRecusaSemAcessoAoBancoAsync(Func<ContextoDeTeste, Task> operacao)
    {
        await using var contexto = banco.CriarContexto(null);
        var aberturas = 0;
        contexto.Database.GetDbConnection().StateChange += (_, mudanca) =>
        {
            if (mudanca.CurrentState == ConnectionState.Open)
            {
                aberturas++;
            }
        };

        var erro = await Assert.ThrowsAsync<InvalidOperationException>(() => operacao(contexto));

        Assert.Equal(SemEmpresa, erro.Message);
        Assert.Equal(0, aberturas);
    }
}
