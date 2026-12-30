using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaAlteracaoTests
{
    // Alteração dos dados comuns (RN-24): as mesmas regras do cadastro; uma recusa não altera a pessoa.

    [Fact]
    [Trait("CA", "CA-250")]
    public void Alteracao_do_nome_com_os_demais_dados_validos_e_aceita()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Alterar(pessoa, DadosPessoaValidos.CriarComuns() with { Nome = "Maria Souza" });

        Assert.Equal("Maria Souza", pessoa.Nome);
    }

    [Fact]
    [Trait("CA", "CA-251")]
    public void Alteracao_do_nome_para_dois_caracteres_e_recusada_pela_regra_do_cadastro()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Result resultado = pessoa.Alterar(
            DadosPessoaValidos.CriarComuns() with { Nome = "Al" }, DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        AssertRecusado(resultado, "Pessoa.Nome.TamanhoMinimo", "O nome ou razão social tem no mínimo 3 caracteres.", "Nome");
        Assert.Equal("Maria Silva", pessoa.Nome);
    }

    [Fact]
    public void Alteracao_recusada_nao_altera_nenhum_dado()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Result resultado = pessoa.Alterar(
            DadosPessoaValidos.CriarComuns() with { Nome = "Maria Souza", Telefone = "1133334444", Email = "invalido" },
            DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        Assert.True(resultado.IsFailure);
        Assert.Equal("Maria Silva", pessoa.Nome);
        Assert.Null(pessoa.Telefone);
        Assert.Equal("maria@empresa.com", pessoa.Email);
    }

    [Fact]
    public void Alteracao_normaliza_os_dados_como_o_cadastro()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Alterar(pessoa, DadosPessoaValidos.CriarComuns() with { Nome = "  Maria   Souza  ", Celular = "(11) 98765-4321" });

        Assert.Equal("Maria Souza", pessoa.Nome);
        Assert.Equal("11987654321", pessoa.Celular);
    }

    [Fact]
    [Trait("CA", "CA-23")]
    public void Alteracao_que_marca_a_isencao_grava_isento_no_rg()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { RgInscricaoEstadual = "12.345.678-9" });

        Alterar(
            pessoa,
            DadosPessoaValidos.CriarComuns() with { IsentoInscricaoEstadual = true, RgInscricaoEstadual = "12.345.678-9" });

        Assert.True(pessoa.IsentoInscricaoEstadual);
        Assert.Equal("ISENTO", pessoa.RgInscricaoEstadual);
    }

    [Fact]
    [Trait("CA", "CA-24")]
    public void Alteracao_que_desmarca_a_isencao_sem_rg_deixa_o_rg_vazio()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { IsentoInscricaoEstadual = true });

        Alterar(pessoa, DadosPessoaValidos.CriarComuns() with { IsentoInscricaoEstadual = false });

        Assert.False(pessoa.IsentoInscricaoEstadual);
        Assert.Null(pessoa.RgInscricaoEstadual);
    }

    [Fact]
    [Trait("CA", "CA-512")]
    public void Alteracao_do_rg_para_isento_com_a_isencao_desmarcada_e_recusada()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { RgInscricaoEstadual = "12.345.678-9" });

        Result resultado = pessoa.Alterar(
            DadosPessoaValidos.CriarComuns() with { Nome = "Maria Souza", RgInscricaoEstadual = "ISENTO" },
            DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        AssertRecusado(
            resultado,
            "Pessoa.RgInscricaoEstadual.IsentoSemIndicacao",
            "A isenção deve ser indicada pela caixa de isenção.",
            "RgInscricaoEstadual");
        Assert.False(pessoa.IsentoInscricaoEstadual);
        Assert.Equal("12.345.678-9", pessoa.RgInscricaoEstadual);
        Assert.Equal("Maria Silva", pessoa.Nome);
    }
}
