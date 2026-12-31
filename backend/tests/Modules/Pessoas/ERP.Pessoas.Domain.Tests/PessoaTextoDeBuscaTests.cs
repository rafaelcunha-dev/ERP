using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

/// <summary>Texto de busca da pessoa (RF-06; D41 a D43 da atividade 6.10): nome e apelido em minúsculas, sem acento e separados por "\n".</summary>
public class PessoaTextoDeBuscaTests
{
    [Fact]
    public void O_cadastro_grava_o_nome_e_o_apelido_normalizados_para_a_busca()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Nome = "José da Conceição", NomeFantasia = "Zé ÇÁ" });

        Assert.Equal("jose da conceicao\nze ca", pessoa.TextoDeBusca);
    }

    [Fact]
    public void Sem_apelido_o_texto_de_busca_termina_no_separador()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Nome = "Maria Silva" });

        Assert.Equal("maria silva\n", pessoa.TextoDeBusca);
    }

    [Fact]
    public void A_alteracao_recalcula_o_texto_de_busca()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Alterar(pessoa, DadosPessoaValidos.CriarComuns() with { Nome = "Mário Souza", NomeFantasia = "Marinho" });

        Assert.Equal("mario souza\nmarinho", pessoa.TextoDeBusca);
    }
}
