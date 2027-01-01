using ERP.SharedKernel;
using static ERP.Pessoas.Domain.Tests.CadastroPessoaTeste;

namespace ERP.Pessoas.Domain.Tests;

public class PessoaEnderecosTests
{
    // Lista de endereços (RN-21).

    [Fact]
    [Trait("CA", "CA-152")]
    public void Cadastro_sem_endereco_e_aceito_e_a_pessoa_fica_sem_endereco() =>
        Assert.Empty(Cadastrar(DadosPessoaValidos.Criar()).Enderecos);

    [Fact]
    [Trait("CA", "CA-153")]
    public void Endereco_com_os_obrigatorios_e_sem_complemento_e_codigo_ibge_e_aceito()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Result<Endereco> resultado = pessoa.IncluirEndereco(DadosEnderecoValidos.Criar());

        Assert.True(resultado.IsSuccess);
        Endereco endereco = resultado.Value;
        Assert.Equal([endereco], pessoa.Enderecos);
        Assert.Equal("Matriz", endereco.NomeLocal);
        Assert.Equal("01001000", endereco.Cep);
        Assert.Equal("Praça da Sé", endereco.Logradouro);
        Assert.Equal("100", endereco.Numero);
        Assert.Null(endereco.Complemento);
        Assert.Equal("Sé", endereco.Bairro);
        Assert.Equal("São Paulo", endereco.Cidade);
        Assert.Equal("SP", endereco.Uf);
        Assert.Null(endereco.CodigoIbge);
    }

    [Fact]
    public void Endereco_recusado_nao_e_incluido()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar());

        Result<Endereco> resultado = pessoa.IncluirEndereco(DadosEnderecoValidos.Criar() with { Cep = null });

        Assert.True(resultado.IsFailure);
        Assert.Empty(pessoa.Enderecos);
    }

    // Obrigatórios (RN-21): não informado ou vazio depois da normalização.

    [Theory]
    [Trait("CA", "CA-154")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Endereco_sem_nome_do_local_e_recusado(string? nomeLocal) =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { NomeLocal = nomeLocal },
            "Endereco.NomeLocal.Obrigatorio", "O nome do local é obrigatório.", "NomeLocal");

    [Theory]
    [Trait("CA", "CA-155")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Endereco_sem_cep_e_recusado(string? cep) =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Cep = cep },
            "Endereco.Cep.Obrigatorio", "O CEP é obrigatório.", "Cep");

    [Theory]
    [Trait("CA", "CA-156")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Endereco_sem_logradouro_e_recusado(string? logradouro) =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Logradouro = logradouro },
            "Endereco.Logradouro.Obrigatorio", "O logradouro é obrigatório.", "Logradouro");

    [Theory]
    [Trait("CA", "CA-157")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Endereco_sem_numero_e_recusado(string? numero) =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Numero = numero },
            "Endereco.Numero.Obrigatorio", "O número é obrigatório.", "Numero");

    [Theory]
    [Trait("CA", "CA-158")]
    [Trait("CA", "CA-162")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Endereco_sem_bairro_ou_so_com_espacos_e_recusado(string? bairro) =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Bairro = bairro },
            "Endereco.Bairro.Obrigatorio", "O bairro é obrigatório.", "Bairro");

    [Theory]
    [Trait("CA", "CA-159")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Endereco_sem_cidade_e_recusado(string? cidade) =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Cidade = cidade },
            "Endereco.Cidade.Obrigatorio", "A cidade é obrigatória.", "Cidade");

    [Theory]
    [Trait("CA", "CA-160")]
    [InlineData(null)]
    [InlineData("   ")]
    public void Endereco_sem_uf_e_recusado(string? uf) =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Uf = uf },
            "Endereco.Uf.Obrigatorio", "A UF é obrigatória.", "Uf");

    // Normalização (RN-02 aplicada na RN-21).

    [Fact]
    [Trait("CA", "CA-161")]
    public void Logradouro_e_guardado_normalizado() =>
        Assert.Equal(
            "Rua das Flores",
            Incluido(DadosEnderecoValidos.Criar() with { Logradouro = " Rua  das Flores " }).Logradouro);

    [Fact]
    [Trait("CA", "CA-163")]
    public void Complemento_so_com_espacos_fica_sem_complemento() =>
        Assert.Null(Incluido(DadosEnderecoValidos.Criar() with { Complemento = "   " }).Complemento);

    [Theory]
    [Trait("CA", "CA-176")]
    [InlineData("S/N")]
    [InlineData("123-A")]
    [InlineData("KM 12")]
    public void Numero_e_texto_livre(string numero) =>
        Assert.Equal(numero, Incluido(DadosEnderecoValidos.Criar() with { Numero = numero }).Numero);

    // Tamanhos máximos (RN-21), contados depois da normalização.

    [Fact]
    [Trait("CA", "CA-164")]
    public void Nome_do_local_com_60_caracteres_e_aceito() =>
        Assert.Equal(Texto(60), Incluido(DadosEnderecoValidos.Criar() with { NomeLocal = Texto(60) }).NomeLocal);

    [Fact]
    [Trait("CA", "CA-165")]
    public void Nome_do_local_com_61_caracteres_e_recusado() =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { NomeLocal = Texto(61) },
            "Endereco.NomeLocal.TamanhoMaximo", "O nome do local tem no máximo 60 caracteres.", "NomeLocal");

    [Fact]
    [Trait("CA", "CA-166")]
    public void Logradouro_com_150_caracteres_e_aceito() =>
        Assert.Equal(Texto(150), Incluido(DadosEnderecoValidos.Criar() with { Logradouro = Texto(150) }).Logradouro);

    [Fact]
    [Trait("CA", "CA-167")]
    public void Logradouro_com_151_caracteres_e_recusado() =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Logradouro = Texto(151) },
            "Endereco.Logradouro.TamanhoMaximo", "O logradouro tem no máximo 150 caracteres.", "Logradouro");

    [Fact]
    [Trait("CA", "CA-168")]
    public void Numero_com_20_caracteres_e_aceito() =>
        Assert.Equal(Texto(20), Incluido(DadosEnderecoValidos.Criar() with { Numero = Texto(20) }).Numero);

    [Fact]
    [Trait("CA", "CA-169")]
    public void Numero_com_21_caracteres_e_recusado() =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Numero = Texto(21) },
            "Endereco.Numero.TamanhoMaximo", "O número tem no máximo 20 caracteres.", "Numero");

    [Fact]
    [Trait("CA", "CA-170")]
    public void Complemento_com_150_caracteres_e_aceito() =>
        Assert.Equal(Texto(150), Incluido(DadosEnderecoValidos.Criar() with { Complemento = Texto(150) }).Complemento);

    [Fact]
    [Trait("CA", "CA-171")]
    public void Complemento_com_151_caracteres_e_recusado() =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Complemento = Texto(151) },
            "Endereco.Complemento.TamanhoMaximo", "O complemento tem no máximo 150 caracteres.", "Complemento");

    [Fact]
    [Trait("CA", "CA-172")]
    public void Bairro_com_100_caracteres_e_aceito() =>
        Assert.Equal(Texto(100), Incluido(DadosEnderecoValidos.Criar() with { Bairro = Texto(100) }).Bairro);

    [Fact]
    [Trait("CA", "CA-173")]
    public void Bairro_com_101_caracteres_e_recusado() =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Bairro = Texto(101) },
            "Endereco.Bairro.TamanhoMaximo", "O bairro tem no máximo 100 caracteres.", "Bairro");

    [Fact]
    [Trait("CA", "CA-174")]
    public void Cidade_com_100_caracteres_e_aceita() =>
        Assert.Equal(Texto(100), Incluido(DadosEnderecoValidos.Criar() with { Cidade = Texto(100) }).Cidade);

    [Fact]
    [Trait("CA", "CA-175")]
    public void Cidade_com_101_caracteres_e_recusada() =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Cidade = Texto(101) },
            "Endereco.Cidade.TamanhoMaximo", "A cidade tem no máximo 100 caracteres.", "Cidade");

    // CEP (RN-21): oito dígitos seguidos ou 00000-000, guardado sem o hífen.

    [Theory]
    [Trait("CA", "CA-177")]
    [Trait("CA", "CA-178")]
    [Trait("CA", "CA-188")]
    [InlineData("01001-000")]
    [InlineData("01001000")]
    [InlineData(" 01001-000 ")]
    public void Cep_valido_e_guardado_com_oito_digitos_e_sem_hifen(string cep) =>
        Assert.Equal("01001000", Incluido(DadosEnderecoValidos.Criar() with { Cep = cep }).Cep);

    [Theory]
    [Trait("CA", "CA-179")]
    [Trait("CA", "CA-180")]
    [Trait("CA", "CA-181")]
    [Trait("CA", "CA-189")]
    [InlineData("0100-1000")]
    [InlineData("0100100")]
    [InlineData("010010000")]
    [InlineData("01001-00A")]
    [InlineData("01001 000")]
    public void Cep_fora_do_formato_e_recusado(string cep) =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Cep = cep },
            "Endereco.Cep.Invalido", "O CEP é inválido: informe 8 dígitos, com ou sem hífen (00000-000).", "Cep");

    [Fact]
    public void Cep_com_digitos_de_outro_alfabeto_e_recusado() =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Cep = "٠١٠٠١٠٠٠" },
            "Endereco.Cep.Invalido", "O CEP é inválido: informe 8 dígitos, com ou sem hífen (00000-000).", "Cep");

    // Busca por CEP (RF-03): feita pelo frontend (D1 da atividade 6.1); o cadastro não depende dela.

    [Fact]
    [Trait("CA", "CA-212")]
    public void Cadastro_com_cep_que_a_busca_nao_encontra_e_aceito_com_o_cep_sem_hifen()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Enderecos = [DadosEnderecoValidos.Criar() with { Cep = "99999-999" }],
        });

        Assert.Equal("99999999", Assert.Single(pessoa.Enderecos).Cep);
    }

    [Fact]
    [Trait("CA", "CA-214")]
    public void Cadastro_com_endereco_preenchido_a_mao_sem_codigo_ibge_e_aceito()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with
        {
            Enderecos = [DadosEnderecoValidos.Criar() with { CodigoIbge = null }],
        });

        Endereco endereco = Assert.Single(pessoa.Enderecos);
        Assert.Equal("01001000", endereco.Cep);
        Assert.Equal("Praça da Sé", endereco.Logradouro);
        Assert.Equal("São Paulo", endereco.Cidade);
        Assert.Null(endereco.CodigoIbge);
    }

    // UF (RN-21): uma das 27 unidades federativas, guardada em maiúsculas.

    [Theory]
    [Trait("CA", "CA-182")]
    [Trait("CA", "CA-190")]
    [InlineData("sp")]
    [InlineData(" sp ")]
    public void Uf_e_guardada_em_maiusculas(string uf) =>
        Assert.Equal("SP", Incluido(DadosEnderecoValidos.Criar() with { Uf = uf }).Uf);

    [Theory]
    [Trait("CA", "CA-183")]
    [Trait("CA", "CA-184")]
    [InlineData("XX")]
    [InlineData("S")]
    [InlineData("SPP")]
    [InlineData("S1")]
    public void Uf_que_nao_e_unidade_federativa_e_recusada(string uf) =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { Uf = uf },
            "Endereco.Uf.Invalido", "A UF é inválida.", "Uf");

    [Fact]
    public void As_27_unidades_federativas_sao_aceitas()
    {
        string[] ufs =
            "AC AL AP AM BA CE DF ES GO MA MT MS MG PA PB PR PE PI RJ RN RS RO RR SC SP SE TO".Split(' ');

        Assert.Equal(27, ufs.Length);
        Assert.All(ufs, uf => Assert.Equal(uf, Incluido(DadosEnderecoValidos.Criar() with { Uf = uf }).Uf));
    }

    // Código IBGE (RN-21): opcional; quando informado, exatamente 7 dígitos.

    [Theory]
    [Trait("CA", "CA-185")]
    [Trait("CA", "CA-191")]
    [InlineData("3550308")]
    [InlineData(" 3550308 ")]
    public void Codigo_ibge_com_7_digitos_e_aceito(string codigo) =>
        Assert.Equal("3550308", Incluido(DadosEnderecoValidos.Criar() with { CodigoIbge = codigo }).CodigoIbge);

    [Theory]
    [Trait("CA", "CA-186")]
    [Trait("CA", "CA-187")]
    [InlineData("355030")]
    [InlineData("35503080")]
    [InlineData("35503A8")]
    public void Codigo_ibge_fora_do_formato_e_recusado(string codigo) =>
        AssertEnderecoRecusado(
            DadosEnderecoValidos.Criar() with { CodigoIbge = codigo },
            "Endereco.CodigoIbge.Invalido", "O código IBGE do município é inválido: informe 7 dígitos.", "CodigoIbge");

    [Fact]
    [Trait("CA", "CA-192")]
    public void Codigo_ibge_so_com_espacos_fica_sem_codigo() =>
        Assert.Null(Incluido(DadosEnderecoValidos.Criar() with { CodigoIbge = "   " }).CodigoIbge);

    // Ordem dos erros (forma, B4) e mesma validação no cadastro (forma, C1).

    [Fact]
    public void Erros_de_um_endereco_vem_na_ordem_do_formulario()
    {
        Result<Endereco> resultado = Incluir(new DadosEndereco
        {
            Cep = "123",
            Complemento = Texto(151),
            Uf = "XX",
            CodigoIbge = "1",
        });

        Assert.Equal(
            [
                new Error("Endereco.NomeLocal.Obrigatorio", "O nome do local é obrigatório.", field: "NomeLocal"),
                new Error("Endereco.Cep.Invalido", "O CEP é inválido: informe 8 dígitos, com ou sem hífen (00000-000).", field: "Cep"),
                new Error("Endereco.Logradouro.Obrigatorio", "O logradouro é obrigatório.", field: "Logradouro"),
                new Error("Endereco.Numero.Obrigatorio", "O número é obrigatório.", field: "Numero"),
                new Error("Endereco.Complemento.TamanhoMaximo", "O complemento tem no máximo 150 caracteres.", field: "Complemento"),
                new Error("Endereco.Bairro.Obrigatorio", "O bairro é obrigatório.", field: "Bairro"),
                new Error("Endereco.Cidade.Obrigatorio", "A cidade é obrigatória.", field: "Cidade"),
                new Error("Endereco.Uf.Invalido", "A UF é inválida.", field: "Uf"),
                new Error("Endereco.CodigoIbge.Invalido", "O código IBGE do município é inválido: informe 7 dígitos.", field: "CodigoIbge"),
            ],
            resultado.Errors);
    }

    [Fact]
    public void Cadastro_com_endereco_invalido_e_recusado_com_o_mesmo_erro_da_inclusao() =>
        AssertRecusado(
            DadosPessoaValidos.Criar() with { Enderecos = [DadosEnderecoValidos.Criar() with { Cep = null }] },
            "Endereco.Cep.Obrigatorio", "O CEP é obrigatório.", "Enderecos[0].Cep");

    [Fact]
    public void Erros_dos_enderecos_e_dos_contatos_vem_depois_dos_papeis_e_na_ordem_das_listas()
    {
        Result<Pessoa> resultado = Pessoa.Cadastrar(
            DadosPessoaValidos.Criar() with
            {
                Colaborador = new DadosColaborador { Cargo = Texto(151) },
                Enderecos =
                [
                    DadosEnderecoValidos.Criar() with { Cep = null },
                    DadosEnderecoValidos.Criar() with { Uf = "XX" },
                ],
                Contatos =
                [
                    DadosContatoValidos.Criar() with { Nome = null },
                    DadosContatoValidos.Criar() with { Email = "carlos@" },
                ],
            },
            DadosPessoaValidos.Hoje, VerificacoesDoCadastro.SemValoresEmUso);

        Assert.Equal(
            [
                new Error("Colaborador.Cargo.TamanhoMaximo", "O cargo tem no máximo 150 caracteres.", field: "Colaborador.Cargo"),
                new Error("Endereco.Cep.Obrigatorio", "O CEP é obrigatório.", field: "Enderecos[0].Cep"),
                new Error("Endereco.Uf.Invalido", "A UF é inválida.", field: "Enderecos[1].Uf"),
                new Error("Contato.Nome.Obrigatorio", "O nome do contato é obrigatório.", field: "Contatos[0].Nome"),
                new Error("Contato.Email.FormatoInvalido", "O e-mail do contato não está num formato válido.", field: "Contatos[1].Email"),
            ],
            resultado.Errors);
    }

    [Fact]
    public void Lista_de_enderecos_nao_pode_ser_alterada_por_fora_da_pessoa()
    {
        Pessoa pessoa = Cadastrar(DadosPessoaValidos.Criar() with { Enderecos = [DadosEnderecoValidos.Criar()] });

        Assert.Throws<NotSupportedException>(() => ((ICollection<Endereco>)pessoa.Enderecos).Clear());
        Assert.Single(pessoa.Enderecos);
    }

    private static Result<Endereco> Incluir(DadosEndereco dados) =>
        Cadastrar(DadosPessoaValidos.Criar()).IncluirEndereco(dados);

    private static Endereco Incluido(DadosEndereco dados)
    {
        Result<Endereco> resultado = Incluir(dados);

        Assert.True(resultado.IsSuccess);
        return resultado.Value;
    }

    private static void AssertEnderecoRecusado(DadosEndereco dados, string codigo, string mensagem, string? campo) =>
        AssertRecusado(Incluir(dados), codigo, mensagem, campo);

    private static string Texto(int tamanho) => new('a', tamanho);
}
