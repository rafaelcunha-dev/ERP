using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaFotoTests
{
    // A foto da pessoa excluída não pode ser enviada, trocada nem removida (D3 e D13 da atividade 6.7).

    [Fact]
    public void Pessoa_ativa_aceita_mudanca_de_foto() =>
        Assert.True(Cadastrar(DadosPessoaValidos.Criar()).VerificarMudancaDeFoto().IsSuccess);

    [Fact]
    public void Pessoa_bloqueada_aceita_mudanca_de_foto() =>
        Assert.True(Cadastrar(DadosPessoaValidos.Criar() with { Situacao = SituacaoPessoa.Bloqueada })
            .VerificarMudancaDeFoto().IsSuccess);

    [Fact]
    public void Pessoa_excluida_recusa_mudanca_de_foto_e_continua_excluida()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Excluir(pessoa);

        AssertRecusado(
            pessoa.VerificarMudancaDeFoto(),
            "Pessoa.Excluida", "A pessoa está excluída e precisa ser restaurada antes.", campo: null);
        Assert.True(pessoa.Excluida);
    }

    [Fact]
    public void Pessoa_restaurada_volta_a_aceitar_mudanca_de_foto()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Excluir(pessoa);
        Assert.True(pessoa.Restaurar(VerificacoesDoCadastro.SemValoresEmUso, vendedorResponsavelExercePapel: true).IsSuccess);

        Assert.True(pessoa.VerificarMudancaDeFoto().IsSuccess);
    }
}
