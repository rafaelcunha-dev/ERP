using System.Security.Cryptography;
using Execucao = ERP.Api.Tests.ProcessoDaApi.Execucao;

namespace ERP.Api.Tests;

/// <summary>CA-E05-12 (D5 da atividade 5.7): a Api não inicia sem a chave do token ou com uma chave de menos de 256 bits, e a mensagem não mostra o valor.</summary>
/// <remarks>
/// Api como processo real, pelo ProcessoDaApi, e sem banco: a Api falha antes de atender a qualquer requisição (D4 da atividade 5.9:
/// o WebApplicationFactory tinha uma corrida com a Api que falha no app.Run()). O ambiente Production deixa de fora os user-secrets,
/// para que a chave do desenvolvedor não esconda a falha. A porta 0 evita disputar uma porta fixa se a Api iniciar por engano; nesse
/// caso, o teste falha pelo prazo do ProcessoDaApi.
/// </remarks>
public class InicializacaoDaApiTests
{
    private static CancellationToken Cancelamento => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Sem_a_chave_a_Api_nao_inicia()
    {
        Execucao execucao = await IniciarAsync(chave: null);

        Assert.NotEqual(0, execucao.Codigo);
        Assert.Contains("A configuração Identidade:Token:Chave está ausente.", execucao.Erros, StringComparison.Ordinal);
        AssertSemServidor(execucao);
    }

    [Fact]
    public async Task Com_a_chave_de_menos_de_256_bits_a_Api_nao_inicia_e_nao_mostra_o_valor()
    {
        string chave = Convert.ToBase64String(RandomNumberGenerator.GetBytes(31));

        Execucao execucao = await IniciarAsync(chave);

        Assert.NotEqual(0, execucao.Codigo);
        Assert.Contains("A configuração Identidade:Token:Chave é inválida", execucao.Erros, StringComparison.Ordinal);
        Assert.DoesNotContain(chave, execucao.Saida + execucao.Erros, StringComparison.Ordinal);
        AssertSemServidor(execucao);
    }

    /// <summary>Inicia a Api sem argumentos (modo servidor); chave null deixa a configuração sem a chave do token.</summary>
    private static Task<Execucao> IniciarAsync(string? chave) =>
        ProcessoDaApi.ExecutarAsync(
            new Dictionary<string, string?>
            {
                ["ASPNETCORE_URLS"] = "http://127.0.0.1:0",
                ["Identidade__Token__Emissor"] = ApiDeTeste.Emissor,
                ["Identidade__Token__Publico"] = ApiDeTeste.Publico,
                ["Identidade__Token__Chave"] = chave, // null remove a variável herdada, se houver.
            },
            argumentos: [],
            Cancelamento);

    private static void AssertSemServidor(Execucao execucao) =>
        Assert.DoesNotContain("Now listening on", execucao.Saida + execucao.Erros, StringComparison.Ordinal);
}
