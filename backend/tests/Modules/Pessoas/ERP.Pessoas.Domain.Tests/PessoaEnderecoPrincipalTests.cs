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

    [Fact]
    [Trait("CA", "CA-509")]
    public void Cadastro_com_o_primeiro_e_o_ultimo_marcados_tem_o_ultimo_como_principal()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Enderecos = [Dados("A", principal: true), Dados("B", principal: false), Dados("C", principal: true)],
        });

        Assert.Equal(["A", "B", "C"], pessoa.Enderecos.Select(e => e.NomeLocal));
        AssertPrincipal(pessoa, pessoa.Enderecos[2]);
    }

    // Troca (RN-22 · INV-03).

    [Fact]
    [Trait("CA", "CA-196")]
    public void Marcar_o_secundario_como_principal_troca_o_principal()
    {
        (Pessoa pessoa, Endereco a, Endereco b) = ComPrincipalESecundario();

        Result resultado = pessoa.AlterarEndereco(b.Id, Dados("B", principal: true));

        Assert.True(resultado.IsSuccess);
        Assert.False(a.Principal);
        AssertPrincipal(pessoa, b);
    }

    // Desmarcar (RN-22 · INV-03): só com outro endereço marcado no lugar.

    [Fact]
    [Trait("CA", "CA-197")]
    public void Retirar_a_marca_do_principal_sem_outro_marcado_e_recusado()
    {
        (Pessoa pessoa, Endereco a, _) = ComPrincipalESecundario();

        AssertRecusado(
            pessoa.AlterarEndereco(a.Id, Dados("A", principal: false)),
            "Endereco.Principal.DefinirOutro", "Para retirar a marca de principal, defina outro endereço como principal.", "Principal");
        AssertPrincipal(pessoa, a);
    }

    [Fact]
    [Trait("CA", "CA-198")]
    public void Retirar_a_marca_do_unico_endereco_e_recusado()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Endereco a = Incluido(pessoa, Dados("A", principal: true));

        AssertRecusado(
            pessoa.AlterarEndereco(a.Id, Dados("A", principal: false)),
            "Endereco.Principal.Obrigatorio", "A pessoa com endereços precisa ter um endereço principal.", "Principal");
        AssertPrincipal(pessoa, a);
    }

    // Remoção (RN-22 · INV-03).

    [Fact]
    [Trait("CA", "CA-199")]
    public void Remover_o_secundario_mantem_o_principal()
    {
        (Pessoa pessoa, Endereco a, Endereco b) = ComPrincipalESecundario();

        Result resultado = pessoa.RemoverEndereco(b.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Equal([a], pessoa.Enderecos);
        AssertPrincipal(pessoa, a);
    }

    [Fact]
    [Trait("CA", "CA-200")]
    public void Remover_o_principal_havendo_outros_e_recusado()
    {
        (Pessoa pessoa, Endereco a, Endereco b) = ComPrincipalESecundario();

        AssertRecusado(
            pessoa.RemoverEndereco(a.Id),
            "Endereco.Remocao.Principal", "Defina outro endereço como principal antes de remover este.", campo: null);
        Assert.Equal([a, b], pessoa.Enderecos);
        AssertPrincipal(pessoa, a);
    }

    [Fact]
    [Trait("CA", "CA-201")]
    public void Remover_o_antigo_principal_depois_da_troca_e_aceito()
    {
        (Pessoa pessoa, Endereco a, Endereco b) = ComPrincipalESecundario();

        Assert.True(pessoa.AlterarEndereco(b.Id, Dados("B", principal: true)).IsSuccess);
        Result resultado = pessoa.RemoverEndereco(a.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Equal([b], pessoa.Enderecos);
        AssertPrincipal(pessoa, b);
    }

    [Fact]
    [Trait("CA", "CA-202")]
    public void Remover_o_unico_endereco_deixa_a_pessoa_sem_endereco()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Endereco a = Incluido(pessoa, Dados("A", principal: true));

        Result resultado = pessoa.RemoverEndereco(a.Id);

        Assert.True(resultado.IsSuccess);
        Assert.Empty(pessoa.Enderecos);
    }

    // Alteração dos dados (forma, A2 e C2): substitui os dados e mantém o mesmo endereço.

    [Fact]
    public void Alteracao_guarda_os_dados_novos_no_mesmo_endereco()
    {
        (Pessoa pessoa, Endereco a, Endereco b) = ComPrincipalESecundario();

        Result resultado = pessoa.AlterarEndereco(
            b.Id, Dados("Filial", principal: false) with { Cep = "20040-002", Complemento = "Sala 2" });

        Assert.True(resultado.IsSuccess);
        Assert.Same(b, pessoa.Enderecos[1]);
        Assert.Equal("Filial", b.NomeLocal);
        Assert.Equal("20040002", b.Cep);
        Assert.Equal("Sala 2", b.Complemento);
        AssertPrincipal(pessoa, a);
    }

    [Fact]
    public void Alteracao_com_dados_invalidos_e_recusada_e_nao_altera_o_endereco()
    {
        (Pessoa pessoa, Endereco a, Endereco b) = ComPrincipalESecundario();

        AssertRecusado(
            pessoa.AlterarEndereco(b.Id, Dados("Filial", principal: true) with { Cep = null }),
            "Endereco.Cep.Obrigatorio", "O CEP é obrigatório.", "Cep");
        Assert.Equal("B", b.NomeLocal);
        AssertPrincipal(pessoa, a);
    }

    [Fact]
    public void Na_alteracao_os_erros_dos_dados_vem_antes_do_erro_do_principal()
    {
        (Pessoa pessoa, Endereco a, _) = ComPrincipalESecundario();

        Result resultado = pessoa.AlterarEndereco(a.Id, Dados("A", principal: false) with { Bairro = null });

        Assert.Equal(
            [
                new Error("Endereco.Bairro.Obrigatorio", "O bairro é obrigatório.", field: "Bairro"),
                new Error(
                    "Endereco.Principal.DefinirOutro",
                    "Para retirar a marca de principal, defina outro endereço como principal.", field: "Principal"),
            ],
            resultado.Errors);
    }

    [Fact]
    public void Alterar_o_secundario_sem_a_marca_mantem_o_principal()
    {
        (Pessoa pessoa, Endereco a, Endereco b) = ComPrincipalESecundario();

        Assert.True(pessoa.AlterarEndereco(b.Id, Dados("B", principal: false)).IsSuccess);
        AssertPrincipal(pessoa, a);
    }

    [Fact]
    public void Alterar_o_principal_mantendo_a_marca_e_aceito()
    {
        (Pessoa pessoa, Endereco a, _) = ComPrincipalESecundario();

        Assert.True(pessoa.AlterarEndereco(a.Id, Dados("Matriz nova", principal: true)).IsSuccess);
        Assert.Equal("Matriz nova", a.NomeLocal);
        AssertPrincipal(pessoa, a);
    }

    // Endereço inexistente (forma, A4): recusa, não exceção; os dados não são validados.

    [Fact]
    public void Alterar_endereco_inexistente_e_recusado()
    {
        (Pessoa pessoa, _, _) = ComPrincipalESecundario();

        AssertRecusado(
            pessoa.AlterarEndereco(Guid.CreateVersion7(), new DadosEndereco()),
            "Endereco.NaoEncontrado", "O endereço não foi encontrado.", campo: null);
    }

    [Fact]
    public void Remover_endereco_inexistente_e_recusado()
    {
        (Pessoa pessoa, Endereco a, Endereco b) = ComPrincipalESecundario();

        AssertRecusado(
            pessoa.RemoverEndereco(Guid.CreateVersion7()),
            "Endereco.NaoEncontrado", "O endereço não foi encontrado.", campo: null);
        Assert.Equal([a, b], pessoa.Enderecos);
    }

    // Pessoa com o endereço A como principal e o endereço B como secundário.
    private static (Pessoa Pessoa, Endereco A, Endereco B) ComPrincipalESecundario()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());
        Endereco a = Incluido(pessoa, Dados("A", principal: true));
        Endereco b = Incluido(pessoa, Dados("B", principal: false));

        return (pessoa, a, b);
    }

    private static Endereco Incluido(Pessoa pessoa, DadosEndereco dados)
    {
        Result<Endereco> resultado = pessoa.IncluirEndereco(dados);

        Assert.True(resultado.IsSuccess);
        return resultado.Value;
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
