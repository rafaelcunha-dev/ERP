using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace ERP.Api.Tests;

/// <summary>CA-E05-12 (D5 da atividade 5.7): a Api não inicia sem a chave do token ou com uma chave de menos de 256 bits, e a mensagem não mostra o valor.</summary>
/// <remarks>
/// Fábrica própria, sem banco: a Api falha antes de atender a qualquer requisição. A chave entra pela última fonte de configuração,
/// acima dos user-secrets do ambiente Development, para que a chave do desenvolvedor não esconda a falha.
/// </remarks>
public class InicializacaoDaApiTests
{
    [Fact]
    public void Sem_a_chave_a_Api_nao_inicia()
    {
        OptionsValidationException excecao = Iniciar(chave: "");

        Assert.Contains("A configuração Identidade:Token:Chave está ausente.", excecao.Failures);
    }

    [Fact]
    public void Com_a_chave_de_menos_de_256_bits_a_Api_nao_inicia_e_nao_mostra_o_valor()
    {
        string chave = Convert.ToBase64String(RandomNumberGenerator.GetBytes(31));

        OptionsValidationException excecao = Iniciar(chave);

        Assert.Contains(
            excecao.Failures,
            falha => falha.StartsWith("A configuração Identidade:Token:Chave é inválida", StringComparison.Ordinal));
        Assert.DoesNotContain(chave, excecao.ToString(), StringComparison.Ordinal);
    }

    private static OptionsValidationException Iniciar(string chave)
    {
        using var api = new WebApplicationFactory<Program>();
        using var fabrica = api.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration(configuracao =>
            configuracao.AddInMemoryCollection(new Dictionary<string, string?> { ["Identidade:Token:Chave"] = chave })));

        return Assert.Throws<OptionsValidationException>(() => fabrica.Server);
    }
}
