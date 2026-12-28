using System.Security.Cryptography;
using ERP.Identidade.Infrastructure.Seguranca;
using Microsoft.Extensions.Options;

namespace ERP.Identidade.Infrastructure.Tests;

/// <summary>
/// Configuração do token conferida na inicialização (D5 e D6 da atividade 5.7; ADR 0005, seção 5): a chave, o emissor e o
/// público são obrigatórios, a chave tem pelo menos 256 bits em Base64, e a mensagem nunca mostra o valor. Testes técnicos,
/// sem Trait; a inicialização da Api (CA-E05-12) é testada no ERP.Api.Tests.
/// </summary>
public class ValidacaoDasOpcoesDoTokenTests
{
    private const string Ausente = "A configuração Identidade:Token:{0} está ausente.";
    private const string ChaveInvalida =
        "A configuração Identidade:Token:Chave é inválida: use 256 bits aleatórios em Base64 (ver o README).";

    private readonly ValidacaoDasOpcoesDoToken _validacao = new();

    [Fact]
    public void Aceita_emissor_publico_e_chave_de_256_bits() =>
        Assert.True(Validar(Opcoes()).Succeeded);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Recusa_a_chave_ausente(string chave) =>
        Assert.Equal([string.Format(null, Ausente, "Chave")], Falhas(Opcoes(chave: chave)));

    [Fact]
    public void Recusa_a_chave_de_menos_de_256_bits_sem_mostrar_o_valor()
    {
        string chave = Convert.ToBase64String(RandomNumberGenerator.GetBytes(31));

        ValidateOptionsResult resultado = Validar(Opcoes(chave: chave));

        Assert.Equal([ChaveInvalida], resultado.Failures);
        Assert.DoesNotContain(chave, resultado.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Recusa_a_chave_que_nao_e_Base64_sem_mostrar_o_valor()
    {
        string chave = "não é Base64, mas tem bem mais de 32 caracteres!";

        ValidateOptionsResult resultado = Validar(Opcoes(chave: chave));

        Assert.Equal([ChaveInvalida], resultado.Failures);
        Assert.DoesNotContain(chave, resultado.FailureMessage, StringComparison.Ordinal);
    }

    [Fact]
    public void Recusa_o_emissor_ausente() =>
        Assert.Equal([string.Format(null, Ausente, "Emissor")], Falhas(Opcoes(emissor: "")));

    [Fact]
    public void Recusa_o_publico_ausente() =>
        Assert.Equal([string.Format(null, Ausente, "Publico")], Falhas(Opcoes(publico: "")));

    [Fact]
    public void Junta_todas_as_falhas_numa_so_recusa() =>
        Assert.Equal(
            [string.Format(null, Ausente, "Emissor"), string.Format(null, Ausente, "Publico"), string.Format(null, Ausente, "Chave")],
            Falhas(new OpcoesDoToken()));

    private static OpcoesDoToken Opcoes(string emissor = "erp-teste", string publico = "erp-teste-api", string? chave = null) =>
        new()
        {
            Emissor = emissor,
            Publico = publico,
            Chave = chave ?? Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
        };

    private ValidateOptionsResult Validar(OpcoesDoToken opcoes) => _validacao.Validate(Options.DefaultName, opcoes);

    private IEnumerable<string> Falhas(OpcoesDoToken opcoes) => Validar(opcoes).Failures ?? [];
}
