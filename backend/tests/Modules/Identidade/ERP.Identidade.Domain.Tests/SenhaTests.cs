using ERP.SharedKernel;

namespace ERP.Identidade.Domain.Tests;

public class SenhaTests
{
    // Aceita: de 15 a 128 caracteres, usada exatamente como digitada (RN-ID-07).

    [Theory]
    [Trait("CA", "CA-ID-37")]
    [Trait("CA", "CA-ID-39")]
    [InlineData(15)]
    [InlineData(128)]
    public void Senha_no_limite_do_tamanho_e_aceita(int tamanho)
    {
        string texto = new('a', tamanho);

        Assert.Equal(texto, Senha.Criar(texto).Value.Texto);
    }

    [Fact]
    [Trait("CA", "CA-ID-42")]
    public void Espacos_nas_pontas_contam_e_sao_mantidos()
    {
        string texto = " " + new string('a', 13) + " ";

        Assert.Equal(texto, Senha.Criar(texto).Value.Texto);
    }

    [Fact]
    [Trait("CA", "CA-ID-43")]
    public void Senha_sem_regras_de_composicao_e_aceita() =>
        Assert.Equal("cavalo bateria grampo", Senha.Criar("cavalo bateria grampo").Value.Texto);

    [Fact]
    [Trait("CA", "CA-ID-107")]
    public void Emoji_conta_como_um_caractere()
    {
        string texto = "🌵🌵🌵" + new string('a', 12);

        Assert.Equal(texto, Senha.Criar(texto).Value.Texto);
    }

    [Fact]
    public void Emojis_nao_contam_em_dobro_no_minimo() =>
        AssertRecusado(Senha.Criar("🌵🌵" + new string('a', 12)),
            "Senha.TamanhoMinimo", "A senha tem no mínimo 15 caracteres.");

    // Recusada: obrigatória e tamanho (RN-ID-07).

    [Theory]
    [Trait("CA", "CA-ID-41")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("               ")]
    public void Senha_nao_informada_ou_so_de_espacos_e_recusada(string? texto) =>
        AssertRecusado(Senha.Criar(texto), "Senha.Obrigatoria", "A senha é obrigatória.");

    [Fact]
    [Trait("CA", "CA-ID-38")]
    [Trait("CA", "CA-ID-103")]
    public void Senha_com_14_caracteres_e_recusada() =>
        AssertRecusado(Senha.Criar(new string('a', 14)),
            "Senha.TamanhoMinimo", "A senha tem no mínimo 15 caracteres.");

    [Fact]
    [Trait("CA", "CA-ID-40")]
    public void Senha_com_129_caracteres_e_recusada() =>
        AssertRecusado(Senha.Criar(new string('a', 129)),
            "Senha.TamanhoMaximo", "A senha tem no máximo 128 caracteres.");

    // Senha oculta (D9 da atividade 5.4): a senha nunca é exibida (RN-ID-07).

    [Fact]
    public void ToString_nao_revela_a_senha()
    {
        const string texto = "cavalo bateria grampo";

        Assert.DoesNotContain(texto, Senha.Criar(texto).Value.ToString());
    }

    private static void AssertRecusado(Result<Senha> resultado, string codigo, string mensagem)
    {
        Assert.True(resultado.IsFailure);
        Assert.Equal([new Error(codigo, mensagem)], resultado.Errors);
    }
}
