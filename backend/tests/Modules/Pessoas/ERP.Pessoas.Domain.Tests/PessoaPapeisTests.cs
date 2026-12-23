using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaPapeisTests
{
    // Regra geral dos papéis (RN-15).

    [Fact]
    [Trait("CA", "CA-80")]
    public void Cadastro_sem_papeis_e_aceito_e_a_pessoa_fica_sem_nenhum_papel()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Assert.Null(pessoa.Cliente);
    }
}
