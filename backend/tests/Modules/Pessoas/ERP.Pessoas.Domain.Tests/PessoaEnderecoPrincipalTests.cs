using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaEnderecoPrincipalTests
{
    // Inclusão (RN-22 · INV-03).

    [Fact]
    [Trait("CA", "CA-193")]
    public void Primeiro_endereco_incluido_sem_a_marca_e_o_principal()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Endereco a = Incluir(pessoa, principal: false);

        AssertPrincipal(pessoa, a);
    }

    [Fact]
    [Trait("CA", "CA-194")]
    public void Novo_endereco_sem_a_marca_entra_como_secundario()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Endereco a = Incluir(pessoa, principal: true);

        Endereco b = Incluir(pessoa, principal: false);

        Assert.False(b.Principal);
        AssertPrincipal(pessoa, a);
    }

    [Fact]
    [Trait("CA", "CA-195")]
    public void Novo_endereco_com_a_marca_passa_a_ser_o_principal()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Endereco a = Incluir(pessoa, principal: true);

        Endereco b = Incluir(pessoa, principal: true);

        Assert.False(a.Principal);
        AssertPrincipal(pessoa, b);
    }

    // Cadastro com a lista de endereços: a inclusão é aplicada na ordem da lista (Parte 2, decisão 2A).

    [Fact]
    public void Cadastro_sem_endereco_marcado_tem_o_primeiro_como_principal()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Enderecos = [Dados("A", principal: false), Dados("B", principal: false)],
        });

        Assert.Equal(["A", "B"], pessoa.Enderecos.Select(e => e.NomeLocal));
        AssertPrincipal(pessoa, pessoa.Enderecos[0]);
    }

    [Fact]
    public void Cadastro_com_varios_enderecos_marcados_tem_o_ultimo_marcado_como_principal()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Enderecos = [Dados("A", principal: true), Dados("B", principal: true), Dados("C", principal: false)],
        });

        AssertPrincipal(pessoa, pessoa.Enderecos[1]);
    }

    private static DadosEndereco Dados(string nomeLocal, bool principal) =>
        DadosEnderecoValidos.Criar() with { NomeLocal = nomeLocal, Principal = principal };

    private static Endereco Incluir(Pessoa pessoa, bool principal)
    {
        Result<Endereco> resultado =
            pessoa.IncluirEndereco(DadosEnderecoValidos.Criar() with { Principal = principal });

        Assert.True(resultado.IsSuccess);
        return resultado.Value;
    }

    // INV-03: com endereços, exatamente um é o principal.
    private static void AssertPrincipal(Pessoa pessoa, Endereco esperado) =>
        Assert.Equal([esperado], pessoa.Enderecos.Where(e => e.Principal));
}
